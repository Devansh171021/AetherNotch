use serde::Serialize;
use std::collections::HashSet;
use std::fs;
use std::path::{Path, PathBuf};
use std::process::Command;
use std::sync::{
    atomic::{AtomicBool, Ordering},
    Arc, Mutex,
};
use std::time::UNIX_EPOCH;

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct IndexedEntry {
    pub name: String,
    #[serde(skip_serializing)]
    pub name_lower: String,
    pub path: String,
    pub folder: String,
    pub kind: String, // "app" | "file" | "folder"
    pub size: u64,
    pub modified_secs: u64,
}

#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct SearchResponse {
    pub total_indexed: usize,
    pub is_indexing: bool,
    pub hits: Vec<IndexedEntry>,
}

pub struct SystemIndexer {
    entries: Arc<Mutex<Vec<IndexedEntry>>>,
    indexing: Arc<AtomicBool>,
}

impl SystemIndexer {
    pub fn new() -> Self {
        let idx = Self {
            entries: Arc::new(Mutex::new(Vec::new())),
            indexing: Arc::new(AtomicBool::new(false)),
        };
        idx.start_reindex();
        idx
    }

    pub fn start_reindex(&self) {
        if self.indexing.swap(true, Ordering::SeqCst) {
            return;
        }
        let entries = Arc::clone(&self.entries);
        let indexing = Arc::clone(&self.indexing);

        std::thread::spawn(move || {
            let mut list: Vec<IndexedEntry> = Vec::with_capacity(32_000);
            let mut seen_apps: HashSet<String> = HashSet::new();

            // Phase 1A: All Installed Win32 + UWP / Microsoft Store Apps
            for app in scan_all_installed_apps() {
                if seen_apps.insert(app.name_lower.clone()) {
                    list.push(app);
                }
            }

            // Publish apps immediately so app search works in <1s
            if let Ok(mut g) = entries.lock() {
                *g = list.clone();
            }

            // Phase 1B: Priority User Folders (fast, deep)
            let priority_roots: Vec<PathBuf> = [
                dirs::desktop_dir(),
                dirs::download_dir(),
                dirs::document_dir(),
                dirs::picture_dir(),
                dirs::audio_dir(),
                dirs::video_dir(),
            ]
            .into_iter()
            .flatten()
            .collect();

            let mut visited_dirs: HashSet<String> = HashSet::new();
            for root in &priority_roots {
                walk_dir(root, 6, 45_000, &mut visited_dirs, &mut list);
            }

            if let Ok(mut g) = entries.lock() {
                *g = list.clone();
            }

            // Phase 2: Full System Multi-Drive Index (C:\, D:\, E:\, ... up to 140,000 entries)
            #[cfg(windows)]
            {
                for letter in b'C'..=b'Z' {
                    let drv = PathBuf::from(format!("{}:\\", letter as char));
                    if drv.exists() {
                        walk_dir(&drv, 8, 140_000, &mut visited_dirs, &mut list);
                        if let Ok(mut g) = entries.lock() {
                            *g = list.clone();
                        }
                        if list.len() >= 140_000 {
                            break;
                        }
                    }
                }
            }

            if let Ok(mut g) = entries.lock() {
                *g = list;
            }
            indexing.store(false, Ordering::SeqCst);
        });
    }

    pub fn search(&self, query: &str, filter: &str, limit: usize) -> SearchResponse {
        let q = query.trim();
        let is_indexing = self.indexing.load(Ordering::SeqCst);
        let guard = self.entries.lock().unwrap();
        let total_indexed = guard.len();

        if q.is_empty() {
            return SearchResponse {
                total_indexed,
                is_indexing,
                hits: vec![],
            };
        }

        // Direct path browsing (e.g. C:\Users\ or D:\)
        #[cfg(windows)]
        if q.len() >= 2 && q.as_bytes()[1] == b':' {
            let p = Path::new(q);
            let dir = if p.is_dir() { p } else { p.parent().unwrap_or(p) };
            let prefix = if p.is_dir() {
                String::new()
            } else {
                p.file_name().and_then(|s| s.to_str()).unwrap_or("").to_lowercase()
            };
            let mut dir_hits = Vec::new();
            if let Ok(rd) = fs::read_dir(dir) {
                for ent in rd.flatten().take(80) {
                    let name = ent.file_name().to_string_lossy().to_string();
                    let nl = name.to_lowercase();
                    if !prefix.is_empty() && !nl.contains(&prefix) {
                        continue;
                    }
                    let meta = ent.metadata().ok();
                    let is_dir = meta.as_ref().map(|m| m.is_dir()).unwrap_or(false);
                    let size = meta.as_ref().map(|m| m.len()).unwrap_or(0);
                    let modified_secs = meta
                        .and_then(|m| m.modified().ok())
                        .and_then(|t| t.duration_since(UNIX_EPOCH).ok())
                        .map(|d| d.as_secs())
                        .unwrap_or(0);
                    let path_str = ent.path().to_string_lossy().to_string();
                    dir_hits.push(IndexedEntry {
                        name,
                        name_lower: nl,
                        path: path_str,
                        folder: dir.to_string_lossy().to_string(),
                        kind: if is_dir { "folder".into() } else { "file".into() },
                        size,
                        modified_secs,
                    });
                }
            }
            dir_hits.sort_by(|a, b| a.kind.cmp(&b.kind).then(a.name_lower.cmp(&b.name_lower)));
            dir_hits.truncate(limit);
            return SearchResponse {
                total_indexed,
                is_indexing,
                hits: dir_hits,
            };
        }

        let tokens: Vec<String> = q
            .to_lowercase()
            .split_whitespace()
            .map(|s| s.to_string())
            .collect();
        if tokens.is_empty() {
            return SearchResponse { total_indexed, is_indexing, hits: vec![] };
        }
        let full_q = q.to_lowercase();

        let mut scored: Vec<(i32, usize)> = Vec::with_capacity(256);

        for (i, item) in guard.iter().enumerate() {
            match filter {
                "apps" if item.kind != "app" => continue,
                "files" if item.kind != "file" => continue,
                "folders" if item.kind != "folder" => continue,
                _ => {}
            }

            let mut matched = true;
            for tok in &tokens {
                if !item.name_lower.contains(tok.as_str()) {
                    matched = false;
                    break;
                }
            }
            if !matched {
                continue;
            }

            let mut score: i32 = 100;
            if item.kind == "app" {
                score += 500;
            } else if item.kind == "folder" {
                score += 15;
            }

            if item.name_lower == full_q {
                score += 200;
            } else if item.name_lower.starts_with(&full_q) {
                score += 120;
            } else if item.name_lower.starts_with(&tokens[0]) {
                score += 60;
            }

            // Prefer shorter filenames (closer match) & recent modifications
            score -= (item.name_lower.len() as i32).min(60);
            if item.modified_secs > 1_700_000_000 {
                score += 10;
            }

            scored.push((score, i));
        }

        scored.sort_by(|a, b| b.0.cmp(&a.0));
        let hits: Vec<IndexedEntry> = scored
            .into_iter()
            .take(limit)
            .map(|(_, idx)| guard[idx].clone())
            .collect();

        SearchResponse {
            total_indexed,
            is_indexing,
            hits,
        }
    }
}

fn should_skip_dir(name_lower: &str, full_lower: &str) -> bool {
    matches!(
        name_lower,
        "$recycle.bin"
            | "system volume information"
            | "node_modules"
            | ".git"
            | "winsxs"
            | "servicing"
            | "installer"
            | "assembly"
            | "package cache"
            | "temp"
            | "tmp"
            | "cache"
            | "code cache"
            | "gpucache"
            | "crashdumps"
            | "__pycache__"
            | ".cargo"
            | ".rustup"
            | "target"
            | "windowsapps"
    ) || full_lower.contains("\\appdata\\local\\packages\\")
        || full_lower.contains("\\windows\\system32\\driverstore")
        || full_lower.contains("\\windows\\softwaredistribution")
}

fn walk_dir(
    dir: &Path,
    depth: u8,
    max_entries: usize,
    visited: &mut HashSet<String>,
    out: &mut Vec<IndexedEntry>,
) {
    if depth == 0 || out.len() >= max_entries {
        return;
    }
    let dir_key = dir.to_string_lossy().to_lowercase();
    if !visited.insert(dir_key.clone()) {
        return;
    }

    let Ok(rd) = fs::read_dir(dir) else {
        return;
    };
    let folder_str = dir.to_string_lossy().to_string();

    for entry in rd.flatten() {
        if out.len() >= max_entries {
            break;
        }
        let path = entry.path();
        let name = entry.file_name().to_string_lossy().to_string();
        if name.starts_with('.') || name.starts_with('$') {
            continue;
        }
        let name_lower = name.to_lowercase();
        let meta = match entry.metadata() {
            Ok(m) => m,
            Err(_) => continue,
        };
        let is_dir = meta.is_dir();
        let path_str = path.to_string_lossy().to_string();

        if is_dir && should_skip_dir(&name_lower, &path_str.to_lowercase()) {
            continue;
        }

        let size = if is_dir { 0 } else { meta.len() };
        let modified_secs = meta
            .modified()
            .ok()
            .and_then(|t| t.duration_since(UNIX_EPOCH).ok())
            .map(|d| d.as_secs())
            .unwrap_or(0);

        out.push(IndexedEntry {
            name,
            name_lower,
            path: path_str,
            folder: folder_str.clone(),
            kind: if is_dir { "folder".into() } else { "file".into() },
            size,
            modified_secs,
        });

        if is_dir && depth > 1 {
            walk_dir(&path, depth - 1, max_entries, visited, out);
        }
    }
}

#[cfg(windows)]
fn scan_all_installed_apps() -> Vec<IndexedEntry> {
    use std::os::windows::process::CommandExt;
    let ps = r#"
$seen = @{}
try {
  Get-StartApps | ForEach-Object {
    $n = $_.Name.Trim()
    $id = $_.AppID.Trim()
    if ($n -and $id -and -not $seen.ContainsKey($n.ToLower())) {
      $seen[$n.ToLower()] = $true
      Write-Output ($n + '|shell:AppsFolder\' + $id)
    }
  }
} catch {}
$dirs = @(
  (Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs'),
  (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs')
)
foreach ($d in $dirs) {
  if (Test-Path $d) {
    Get-ChildItem -Path $d -Recurse -Filter '*.lnk' -ErrorAction SilentlyContinue | ForEach-Object {
      $n = $_.BaseName.Trim()
      if ($n -notmatch 'Uninstall|Help|ReadMe|Website' -and -not $seen.ContainsKey($n.ToLower())) {
        $seen[$n.ToLower()] = $true
        Write-Output ($n + '|' + $_.FullName)
      }
    }
  }
}
"#;
    let mut apps = Vec::new();
    if let Ok(out) = Command::new("powershell")
        .args(["-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", ps])
        .creation_flags(0x08000000)
        .output()
    {
        for line in String::from_utf8_lossy(&out.stdout).lines() {
            let p: Vec<&str> = line.trim().splitn(2, '|').collect();
            if p.len() == 2 && !p[0].is_empty() && !p[1].is_empty() {
                apps.push(IndexedEntry {
                    name: p[0].to_string(),
                    name_lower: p[0].to_lowercase(),
                    path: p[1].to_string(),
                    folder: "Installed App".into(),
                    kind: "app".into(),
                    size: 0,
                    modified_secs: 0,
                });
            }
        }
    }
    apps
}

#[cfg(not(windows))]
fn scan_all_installed_apps() -> Vec<IndexedEntry> {
    vec![]
}
