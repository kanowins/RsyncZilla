# RsyncZilla Release Notes

## Version 1.7.5 (2026-11-28)

### ✨ New Features & Improvements
- **MCP Binary File & Folder Transfers via `rsync` over SSH**:
  - Added two new Model Context Protocol (MCP) tools — **`upload_to_remote`** and **`download_from_remote`** — allowing AI assistants (Claude, ChatGPT, Cursor, Antigravity, local LLMs) to upload or download binary files, large archives, or entire folders between your Windows PC and remote servers using RsyncZilla's native **`rsync` over SSH** delta-transfer engine (with automatic resume, retry, and configured overwrite rules).
  - Full permission enforcement: in **`🛡️ AI: Confirm`** mode, both upload and download requests display an interactive **`✅ Allow` / `❌ Deny`** confirmation banner showing exact source and destination paths before transferring.
  - Prints live progress/completion notices directly in the terminal while keeping the shell prompt intact and refreshing the remote file browser upon upload.
- **Microsoft Store (MSIX) Packaging & Runtime Support**:
  - Added `StorePackageHelper` to detect Microsoft Store / MSIX installations, disable external `.exe` self-updates when managed by the Store, and expose a stable `AppExecutionAlias` (`%LOCALAPPDATA%\Microsoft\WindowsApps\RsyncAskPass.exe`) for MCP clients.
  - Added automated MSIX build tooling (`build-msix.bat` / `scripts/build-msix.ps1`) with unified `resources.pri` and unplated transparent Windows 11 taskbar icons.

---

## Version 1.7.4 (2026-11-18)

### ✨ New Features & Improvements
- **Formatted Markdown Release Notes & `Help → Release Notes...` Menu**:
  - Added a native WPF Markdown renderer (`MarkdownFlowDocumentBuilder`) to display release notes with styled headings, nested bullet lists, **bold** / *italic* text, `inline code`, `<kbd>` badges, dividers, and clickable hyperlinks in the software update dialog (`UpdateDialog`).
  - Added **`Help → Release Notes...`** (`ReleaseNotesDialog`) so users can browse the full formatted changelog directly inside RsyncZilla at any time.
- **Terminal Focus Restoration on Toolbar Buttons**:
  - Clicking any terminal toolbar button (`AI: Off/Confirm/Auto`, `🤖 MCP`, `📋 Copy`, `📥 Paste`, `🧹 Clear`, `🔄 Reconnect`, `✅ Allow`, `❌ Deny`, `Up`, `Refresh`, `Sync`) no longer steals keyboard focus and immediately returns focus to the live `xterm.js` terminal so you can keep typing right away.
- **Always-Ready Shell Prompt After MCP Commands & Notices**:
  - Tracked the active remote shell prompt (preserving ANSI colors) and ensured that after every MCP command (`execute_terminal_command`) or AI activity notice (`read_terminal_output`, `read_remote_file`, `write_remote_file`, `list_remote_directory`, `🤖 MCP`), the terminal leaves an active, ready-to-type shell prompt without requiring the user to press <kbd>Enter</kbd>.

---

## Version 1.7.3 (2026-11-17)

### ✨ New Features & Improvements
- **Local Quick Navigation Panel (`[🖥️ Local ▾]`) & Enhanced `This PC` View**:
  - Added a quick-navigation dropdown button (`Local ▾`) to the left of the local path bar that opens a categorized popup panel for instant 1-click navigation to:
    - **☁️ Cloud & Apps**: Automatically discovers cloud storage and application folders registered in Windows Explorer's Navigation Pane (`Desktop\NameSpace`, such as **Dropbox**, **OneDrive**, **Google Drive**, **iCloud Drive**, **Nextcloud**, etc.) with their native custom shell icons.
    - **🖴 Drives**: All local, removable, and network drives (`C:`, `E:`, etc.) with drive type and total capacity.
    - **📁 System Folders**: Direct access to `Desktop`, `Downloads`, `Documents`, `Pictures`, `Music`, and `Videos`.
    - **📌 Quick Access (Explorer)**: Automatically reads custom folders pinned to Windows Explorer's Quick Access list.
  - Enriched the root **`This PC`** directory view in the local file table so navigating up (`..`) to `This PC` displays Cloud/App folders, Drives, System Folders, and Quick Access folders together with their real Windows 11 shell icons.

---

## Version 1.7.2 (2026-11-16)

### ✨ Bug Fixes & Stability Improvements
- **Windows 11 Clipboard & MCP Popup Fix (`CLIPBRD_E_CANT_OPEN`)**:
  - Fixed an issue on recent Windows 11 updates where clicking the **`🤖 MCP`** button (or copying terminal text / remote paths) could fail silently without showing the confirmation dialog due to Windows Clipboard History (`cbdhsvc`) locking the clipboard during WPF's `Clipboard.SetText` flush (`0x800401D0 - CLIPBRD_E_CANT_OPEN`).
  - Replaced WPF clipboard writes with an atomic native Win32 clipboard implementation (`OpenClipboard` / `SetClipboardData` / `CloseClipboard` with automatic retry and fallback) across the terminal view and About dialog.

---

## Version 1.7.1 (2026-11-14)

### ✨ Improvements & Fixes
- **On-Demand AI MCP Server Startup**:
  - The MCP server listener is no longer started on application launch; it now activates on demand only when clicking the **`🤖 MCP`** toolbar button or switching a terminal tab from `🔒 AI: Off` to `🛡️ AI: Confirm` / `⚡ AI: Auto`.
  - Updated the `🤖 MCP` configuration dialog to confirm when the MCP server is active and ready.
- **Sandboxed AI Client Compatibility (ChatGPT / Codex / AppContainer)**:
  - Added dual-transport support combining a **localhost TCP loopback listener (`127.0.0.1:49876`)** with a **permissive Named Pipe ACL (`PipeSecurity` + Low Integrity SDDL)** so sandboxed AI desktop clients (such as OpenAI ChatGPT / Codex running under `CodexSandboxOffline` / `CodexSandboxOnline` or MSIX AppContainers) can connect seamlessly.

---

## Version 1.7.0 (2026-11-13)

### ✨ New Features & Improvements
- **Integrated AI MCP Server for SSH Terminal Mode**:
  - Added a built-in **Model Context Protocol (MCP) Server** (`RsyncAskPass.exe --mcp` stdio-to-NamedPipe bridge) allowing external AI assistants (**Antigravity**, **Claude Desktop**, **ChatGPT**, **Cursor**, **Windsurf**, etc.) to interact with live SSH terminal tabs in real time without exposing server credentials.
  - **Per-Tab AI Permission Controls (Default Off)**:
    - **`🔒 AI: Off` (Default)**: Every tab starts with AI access completely disabled and automatically resets to `Off` upon disconnecting.
    - **`🛡️ AI: Confirm` (Read & Confirm)**: AI can freely read terminal screen buffers, list remote directories, and read remote files, while any write or execution action pops up an interactive in-terminal confirmation banner (**`✅ Allow`** / **`❌ Deny`**) showing the exact command before it runs.
    - **`⚡ AI: Auto`**: Grants the AI direct execution access inside the enabled terminal tab without per-command confirmation prompts.
  - **Full Live Terminal Visibility**:
    - Commands run directly inside the active `xterm.js` interactive shell stream so users watch every command, color output, and directory navigation (`cd`) happen live on screen alongside automatic SFTP file tree synchronization.
    - Read-only queries print real-time `[🤖 AI MCP1]` notices in the terminal and application log console.
  - **Multi-Tab MCP Identifiers (`MCP1`, `MCP2`, ...)**:
    - SSH terminal tabs are automatically labeled `(MCP1)`, `(MCP2)`, etc. in the tab title and terminal header so users can easily instruct the AI model which specific server tab to operate on.
  - **One-Click MCP Config Copy (`🤖 MCP`)**:
    - Added a toolbar button that copies the ready-to-paste `mcpServers` JSON snippet with the exact local executable path directly to the clipboard.

---

## Version 1.6.1 (2026-11-05)

### ✨ Bug Fixes & Stability Improvements
- **SFTP Idle Keep-Alive & Transparent Auto-Reconnection**:
  - Added SSH keep-alive packets (`KeepAliveInterval = 15s`) and operation timeouts (`OperationTimeout = 15s`) to prevent idle sessions from silently dropping or hanging on half-open sockets.
  - Added automatic transparent reconnection across all SFTP operations (directory navigation, folder creation, deletion, rename, and file streaming): if the server or NAT router drops an idle connection, RsyncZilla seamlessly reconnects in the background, restores the working directory, and retries the operation.
- **Remote File Browser Resilience**:
  - Prevented the remote file list from clearing to a blank screen when a directory navigation or refresh encounters a transient connection error.
- **Transfer Queue & Rsync Timeout Hardening**:
  - Decoupled post-transfer remote directory refreshes from the transfer queue loop so slow SFTP directory listings never block subsequent file uploads.
  - Added `--timeout=30` and `-o NumberOfPasswordPrompts=1` to `rsync` / `ssh` invocations so stalled network connections fail fast and trigger automatic transfer retries.

---

## Version 1.6.0 (2026-10-04)

### ✨ Open Source Licensing & Compliance
- **Formal MIT License & Multi-License Distribution Architecture**:
  - Added official **MIT License** for RsyncZilla's original C#/WPF source code.
  - Created comprehensive **[THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md)** documenting the aggregate distribution of bundled tools and runtime libraries (`rsync 3.3.0`, `Cygwin API cygwin1.dll`, `OpenSSH ssh.exe`, `OpenSSL`, etc.).
  - **Full GPLv3 Compliance (Section 6)**: Provided clear attribution, direct links to upstream source code tarballs and repositories for `rsync 3.3.0` and Cygwin.
  - Bundled official GNU GPLv3 (`COPYING.gpl3.txt`) and LGPLv3 (`COPYING.lgpl3.txt`) license texts within the distribution package.
  - Updated Inno Setup Windows installer to display license terms and automatically install license and attribution files into the application directory.
- **Enhanced About Dialog**:
  - Added dedicated License status and a direct link to **Third-Party Licenses** that opens formatted documentation on GitHub.
  - Included license details in the "Copy to clipboard" system details export.
- **Documentation**:
  - Updated `README.md` with transparent licensing breakdown and source code references.

---

## Version 1.5.0 (2026-09-28)

### ✨ New Features & Improvements
- **Integrated SSH Terminal with Synchronized Remote File Tree**:
  - Open full interactive SSH terminal sessions directly in dedicated tabs using **xterm.js** and **SSH.NET** shell streaming.
  - Includes a compact, synchronized remote file browser sidebar alongside the terminal.
  - **Dynamic Directory Tracking**: Automatically detects shell navigation commands (`cd`, `cd ~`, `cd ..`, absolute paths, etc.) and synchronizes the file browser tree to the current terminal working directory in real time.
  - **Terminal Tab Disconnect Lifecycle**: Clicking "Disconnect" (or pressing `Ctrl+D` / menu disconnect) cleanly terminates the SSH session and closes the terminal tab.
  - Context menu options in the terminal remote file browser, including **"Open with..."** and download options.
- **Remote-to-Desktop & Windows Explorer Drag & Drop**:
  - Drag and drop files and folders directly from remote server listings (both the main window remote panel and the terminal tree) onto Windows Explorer windows or the Windows Desktop.
  - **Unified Rsync Transfer Engine**: Transfers are natively enqueued into the **Queue** tab and executed via Rsync delta algorithms (`DownloadItemsAsync`), ensuring full progress tracking, speed stats, and reliability.
  - **Zero UI Freezing**: Eliminated blocking synchronous remote SFTP directory traversals on the UI thread when dragging folders.
  - **Persistent Drag-and-Drop Cursor Feedback**: Maintained the native standard drag-and-drop copy cursor across application boundaries until dropped or cancelled with <kbd>Escape</kbd>.

---

## Version 1.4.0 (2026-09-28)

### ✨ New Features & Improvements
- **Encrypted Password Vault for Saved Sites**:
  - Securely store and auto-fill server passwords using native **AES-256-GCM** authenticated encryption with **PBKDF2** key derivation (HMAC-SHA256, 100,000 iterations, and random 32-byte salt).
  - **Opt-in & Zero Plaintext Storage**: Passwords are never saved in plain text. Users can choose to enable the vault with a master password or keep entering credentials manually per session.
  - **Seamless Auto-Connect**: Connecting to a saved site with stored credentials connects directly without credential prompts. If no password is saved yet, entering it in the credentials dialog saves it automatically to the vault.
  - **Inline Password Management**: Added a password field (with plain text toggle `👁` / `🔒`) in the Site Edit dialog to view, set, or update passwords directly when the vault is unlocked.
  - **Vault Lifecycle & Security**: Prompts for master password upon opening Site Manager; automatically locks and clears credentials from RAM when closing Site Manager. Provides options to change the master key or delete/reset the vault.
  - **Password Status Column**: The Site Manager table displays a dedicated "Password" indicator (`Saved` / `—`) for quick visibility.
- **"Open With..." Context Menu**:
  - Added "Open with..." support for remote and local files, enabling seamless editing with any system application alongside automatic remote change detection and upload sync.

---

## Version 1.3.4 (2026-09-25)

### ✨ New Features & Improvements
- **FileZilla Server Import Functionality**:
  - Added native support to auto-detect and import server configurations directly from FileZilla (`%APPDATA%\FileZilla\sitemanager.xml`, `filezilla.xml`, or any exported XML file).
  - Preserves hierarchical folder groupings (`<Folder>`) and displays folder breadcrumbs for categorized sites.
  - Automatically decodes FileZilla's internal SafePath remote directories (e.g. `1 0 4 home 6 debian` → `/home/debian`) and loads configured local initial paths.
  - **Automatic Port 21 to 22 Conversion**: Standard FTP connections configured with port 21 are automatically mapped to port 22 (SSH/SFTP) so they work immediately with RsyncZilla without manual reconfiguration.
  - Interactive import dialog with preview DataGrid, per-site selection checkboxes, Select/Deselect All controls, and duplicate site detection with overwrite options.
- **Enhanced Site Manager UI**:
  - Added **Site Name** column to the Site Manager table to clearly distinguish custom site aliases from raw host addresses.
  - Added **Edit Site** button to quickly update existing server parameters, paths, and friendly names.
  - Added dedicated **Import from FileZilla...** button in the Site Manager dialog and top application menu (`File` → `Import FileZilla Sites...`).

---

## Version 1.3.3 (2026-09-25)

### ✨ Bug Fixes & Improvements
- **Server Permission Protection on Upload (Windows to Linux)**:
  - Resolved a critical issue where uploading to existing remote directories from Windows stripped read and execute permissions (`r-x`) from *others* (`chmod 750`/`700`), causing HTTP 403 Forbidden errors on web servers (e.g. Nginx, Apache).
  - Configured rsync to pass `--no-perms` on local-to-remote uploads, preventing synthetic Windows NTFS ACLs from overwriting existing directory and file permissions on Linux.
  - Added `--chmod=D755,F644` to enforce standard permissions (`755` for directories, `644` for files) on newly created remote items without altering pre-existing files and folders.
  - Added `--omit-dir-times` (`-O`) to prevent non-fatal `failed to set times: Operation not permitted` warnings when syncing directories.
  - Added `--no-owner --no-group` on transfers to eliminate ownership mapping conflicts between Windows user accounts and Linux servers.

---

## Version 1.3.2 (2026-09-18)

### ✨ New Features & UI Polishing
- **Microsoft Fluent UI Color Icon Pack**:
  - Replaced legacy monochrome and flat symbols with the vibrant, modern Microsoft Fluent UI Color icon pack across the application.
  - Updated icons for file browsing, drive types, navigation buttons, folder up-level, and transfer direction indicators.
  - Enhanced transfer direction icons: clear right arrow for local-to-remote uploads and left arrow for remote-to-local downloads.
  - Updated status indicators: vibrant green badge for connected sessions, and modern colored completed/failed transfer queue icons.
- **Improved Directory Transfer Tree Alignment**:
  - Centered expand/collapse vector chevron toggles horizontally within transfer queue tables.
  - Upgraded chevron stroke to high-contrast crisp white on selected table rows, ensuring optimal readability over the system selection highlight.
- **Cleaned Transfer Queue Output**:
  - Filtered out rsync `--stats` calculation summaries and transfer log metadata lines from the directory file tree, keeping only actual transferred files in the container view.

---

## Version 1.3.1 (2026-09-18)

### ✨ Bug Fixes & UI Polishing
- **Fixed Progress Percentage Text Display**:
  - Resolved an issue where the text percentage label displayed over the progress bar remained stuck at `0%` throughout and after file transfers due to missing property change notifications on the calculated progress summary.
- **Vertical Alignment in DataGrid Tables**:
  - Fixed vertical alignment of rows and cells across transfer queues (Queue, Failed, Completed) and file browsers, ensuring text, icons, progress bars, and action buttons are consistently and cleanly centered in height.

---

## Version 1.3.0 (2026-09-17)

### ✨ New Features & Improvements
- **Integrated Flat-Tree Directory Transfer Queue**:
  - Folders in transfer queues (`Active`, `Completed`, and `Failed`) are now treated as expandable container tasks.
  - Expanding a folder inserts individual file items directly into the main table beneath the parent folder, sharing the exact same columns, headers, and main scrollbar.
  - Sub-files feature a clear visual indentation indicator (`↳`) and shaded background styling.
  - Folder expand/collapse is accessible via the chevron toggle button or by double-clicking the folder row.
- **Real-Time Sub-File Progress Tracking**:
  - Live progress display reflects individual sub-file completion, file size, transfer rate, and container percentage in real time.
  - Dynamic folder item counter (`📁 folder_name (X/Y)`).
  - Pre-enumeration of local directory hierarchies prior to transfer for accurate file count and sizing.
  - Dynamic discovery during remote folder downloads seamlessly adds discovered files to the container.
- **Dedicated Size Column in Completed Tab**:
  - Added a `Size` column to the Completed Transfers table for easy visibility into individual file and sub-file transfer sizes.

---

## Version 1.2.2 (2026-09-16)

### ✨ New Features & Improvements
- **Configurable Transfer Overwrite Action (FileZilla Style)**:
  - Added new **`Transfer`** menu with a configurable *Overwrite Action* selector.
  - Supports 4 sync modes:
    1. **Overwrite if size or date differ**: Standard `rsync -avzP` without `--update`. Updates the destination file whenever its size or modification timestamp differs from the source, resolving issues where files with newer destination timestamps were silently skipped.
    2. **Overwrite only if source is newer (`--update`)**: Preserves newer remote modifications when desired.
    3. **Overwrite always (`--ignore-times`)**: Forces rsync delta-block calculation on every selected file.
    4. **Compare by content checksum (`--checksum`)**: Validates differences by file contents instead of modification times.
- **Fixed Menu Drop Alignment on Touch / Tablet PCs**:
  - Ensures menu popups always open left-aligned on all computers, bypassing Windows Tablet PC handedness settings.
- **Persistent User Settings**:
  - Automatically remembers the selected overwrite action across sessions (`%AppData%\RsyncZilla\settings.json`).

---

## Version 1.2.0 (2026-09-15)

### ✨ New Features & Improvements
- **Official Windows Installer (`.exe`) via Inno Setup**:
  - Full Windows setup wizard with Start Menu and Desktop shortcuts, clean Program Files installation, and native uninstaller.
  - Releases now include both the portable `.zip` and the standalone installer `.exe`.
- **In-App One-Click Auto-Update**:
  - The update dialog now features a direct **"⚡ Actualizar Ahora"** button with a real-time download progress bar.
  - Automatically launches the installer, closes RsyncZilla, applies the update, and relaunches the application seamlessly.
- **Verified rsync Delta Uploads for Live Remote Editing**:
  - Live remote file editing uploads saved changes using the robust rsync engine with atomic file replacement.
  - Solves group-permission conflicts when saving shared remote files.
- **Smart Attribute Warning Handling**:
  - Non-fatal attribute errors (`failed to set times: Operation not permitted`) are treated as warnings instead of failing the transfer.

---

## Version 1.1.0 (2026-09-15)

### ✨ New Features & Improvements
- **Verified rsync Delta Uploads for Live Remote Editing**:
  - Live remote file editing now uploads saved changes using the robust rsync engine instead of direct SFTP.
  - Guarantees atomic file replacement and checksum validation on every save.
  - Resolves permission issues when editing files belonging to different users within shared group directories.
- **Smart Timestamp Warning Handling (`failed to set times`)**:
  - Non-fatal attribute errors (`rsync: failed to set times: Operation not permitted`) are now recognized as warnings.
  - Successfully transferred files are no longer sent to the Failed tab when only timestamp synchronization is restricted by the remote OS.
- **Enhanced Log Console**:
  - Added warning level styling (amber/orange) in the Server & rsync log console for clear diagnostic visibility.

---

## Version 1.0.1 (2026-09-14)

### ✨ New Features & Improvements
- **Standard Windows Multi-Selection (Ctrl + Shift)**:
  - `Ctrl + Click`: Toggles individual file selection without unselecting previously chosen items (full Windows Explorer parity).
  - `Shift + Click`: Range selection between the anchor item and the clicked file.
- **Top Application Menu**:
  - `File`: Disconnect, Reconnect, New Tab / Connection, Site Manager, Exit.
  - `Actions`: Upload / Download Selected, New Directory, Refresh All (`F5`), KiTTY Terminal.
  - `View`: Clear completed, clear failed, retry all, clear logs.
  - `Help`: Check for updates, About RsyncZilla, GitHub repository link, Developed by Sumalab link.
- **Auto Update Detection**:
  - Dynamic notification banner in the top menu whenever a newer version is detected.
- **About Dialog**:
  - Detailed build and system environment info with one-click clipboard copying.

---

## Version 1.0.0 (2026-09-14)

Initial public release of **RsyncZilla**, the modern Windows SFTP client with delta-transfer synchronization powered by `rsync`.

### ✨ Key Features
- **High-Performance rsync Delta Sync**: Only transfers modified bytes instead of re-uploading whole files, delivering up to 10x-50x faster updates.
- **Dual-Panel File Explorer**: Intuitive local and remote browsing with file icons, permissions, sorting, and fast path navigation.
- **Live Remote Editing**: Edit remote text and code files in your favorite default text editor with automatic re-synchronization on save.
- **Integrated KiTTY / PuTTY Terminal**: One-click remote terminal launcher with automatic login and directory synchronization.
- **Multi-Tab Session Manager**: Connect to multiple remote servers concurrently in separate tabs with independent paths and states.
- **Site Manager**: Save connection presets for instant access (credentials are kept securely in memory per session).
- **Universal Drag & Drop**:
  - Drag files from **Visual Studio Code** directly into the remote panel.
  - Drag remote files and folders into **Windows Explorer** and Desktop via on-demand OLE streaming (`VirtualFileDataObject`).
  - Drag between local and remote panels to trigger synchronized batch transfers.
- **Rubber-band Marquee Selection**: Fluent multi-item marquee selection by dragging across empty list areas.
