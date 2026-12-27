# Open in Notepad++ 2022 for MS Visual Studio 2022 v1.0.2

A small Visual Studio 2022 extension that adds an **"Open in Notepad++"** command directly to the top-level context menu of files in the Solution Explorer and in the Open Folder / CMake Folder View. Right-click any file and open it in Notepad++ with a single click — no need to dig through the "Open With..." submenu.

## Features

- **Top-level context menu entry** — the command appears in the root context menu of a file, not inside a nested submenu.
- **Works in Solution Explorer and Folder View** — supports both classic `.sln` projects and projects opened as a folder (CMake / Open Folder).
- **Single-click workflow** — no submenus, no additional dialogs.
- **Multi-selection support** — select several files at once and open all of them in Notepad++.
- **Smart executable lookup** — automatically finds `notepad++.exe` in the standard installation paths (`Program Files`, `Program Files (x86)`) or in the system `PATH`.
- **Safe menu state** — the command is shown and enabled only when at least one real file is selected; folders are ignored.

## Requirements

- **Visual Studio 2022** (17.x, any edition: Community, Professional, Enterprise)
- **Notepad++** installed (any recent version)
- Windows 10 / 11

## Installation

### From a `.vsix` package

1. Close all running instances of Visual Studio 2022.
2. Download the latest `OpenInNPP.vsix` from the [Releases](../../releases) page.
3. Double-click the `.vsix` file and follow the installer prompts.
4. Launch Visual Studio 2022.

### From source

```powershell
git clone https://github.com/triksterr/OpenInNPP.git
cd OpenInNPP
```

Open `OpenInNPP.sln` in Visual Studio 2022, switch the configuration to **Release**, and build the solution (**Build → Rebuild Solution**). The resulting `.vsix` will be in `bin\Release\`.

## Usage

1. Open any solution or folder (including CMake projects via **File → Open → Folder**) in Visual Studio 2022.
2. In the **Solution Explorer**, right-click a file (e.g. a `.cs`, `.json`, `.config` file).
3. Click **Открыть в Notepad++** in the top-level context menu.
4. The selected file opens in Notepad++.

![Usage](docs/usage.gif)

## Building from source

### Prerequisites

- Visual Studio 2022 with the **Visual Studio extension development** workload installed.
- .NET Framework 4.7.2 or later.

### Steps

```powershell
git clone https://github.com/triksterr/OpenInNPP.git
cd OpenInNPP
```

1. Open `OpenInNPP.sln` in Visual Studio 2022.
2. Switch the configuration to **Release** and build the solution.
3. Press **F5** to debug the extension in the **Experimental Instance** of Visual Studio.
4. To install into your main Visual Studio, double-click the `.vsix` from `bin\Release\`.

### Automated release (GitHub Actions)

The workflow `.github/workflows/release.yml` runs when a tag matching `v*` is pushed:

1. Update `Version` in `source.extension.vsixmanifest` and `AssemblyVersion`/`AssemblyFileVersion` in `Properties/AssemblyInfo.cs`.
2. Commit and push the changes.
3. Create and push a tag, for example `git tag v1.0.3` and `git push origin v1.0.3`.

The workflow verifies that the tag matches the manifest version, builds the **Release** `OpenInNPP.vsix`, uploads it as a workflow artifact, and creates/updates the GitHub Release with `OpenInNPP.vsix` attached.

### Project structure

```text
OpenInNPP/
├── OpenInNPPPackage.cs               # AsyncPackage entry point
├── OpenInNPPPackage.vsct             # Menu layout and command definitions
├── OpenInNppCommand.cs               # Command implementation
├── source.extension.vsixmanifest     # Extension manifest
├── Resources/                        # Icons and other assets
│   ├── OpenInNppCommand.png
│   └── notepadpp.png
└── README.md
```

## How it works

The extension registers a `VSCT` command with two placements: `IDM_VS_CTXT_ITEMNODE` for the classic Solution Explorer and the Workspace Explorer context menu (`{cfb400f1-5c60-4f3c-856e-180d28def0b7}`, id `0x0002`) for Open Folder / CMake Folder View. Selected file paths are obtained via `IVsMonitorSelection` / `IVsHierarchy.GetCanonicalName` (including multi-selection via `IVsMultiItemSelect`) with a fallback to the `DTE2` automation model (`ProjectItem.FileNames`). The command is hidden unless at least one existing file is selected. For each selected file, `notepad++.exe` is launched.

## Troubleshooting

| Problem | Solution |
|---|---|
| The menu item does not appear | Make sure the extension **Open in Notepad++ 2022** is installed and enabled in **Manage Extensions**, and Visual Studio was restarted. Also check that you right-click a **file**, not a folder, project or solution. |
| `notepad++.exe` is not found | Install Notepad++ to the standard location (`C:\Program Files\Notepad++`) or add its folder to the system `PATH`. |
| The icon is missing | The icon used in the menu must be **16×16 PNG**. Larger icons may not render correctly. |

## Contributing

Pull requests are welcome. For major changes, please open an issue first to discuss what you would like to change.

1. Fork the repository.
2. Create a feature branch: `git checkout -b feature/my-feature`.
3. Commit your changes: `git commit -m "Add some feature"`.
4. Push to the branch: `git push origin feature/my-feature`.
5. Open a Pull Request.

## License

This project is licensed under the MIT License — see the [LICENSE](LICENSE) file for details.

## Acknowledgments

- [Notepad++](https://notepad-plus-plus.org/) — the best lightweight text editor for Windows.
- [Visual Studio Extensibility docs](https://learn.microsoft.com/visualstudio/extensibility/) — the official documentation for VS extension development.
