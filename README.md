# Open in Notepad++ for Visual Studio 2022 v1.0

A small Visual Studio 2022 extension that adds an **"Open in Notepad++"** command directly to the top-level context menu of files in the Solution Explorer. Right-click any file and open it in Notepad++ with a single click — no need to dig through the "Open With..." submenu.

## Features

- **Top-level context menu entry** — the command appears in the root context menu of a file, not inside a nested submenu.
- **Single-click workflow** — no submenus, no additional dialogs.
- **Multi-selection support** — select several files at once and open all of them in Notepad++.
- **Smart executable lookup** — automatically finds `notepad++.exe` in the standard installation paths (`Program Files`, `Program Files (x86)`) or in the system `PATH`.
- **Safe menu state** — the command is enabled only when at least one real file is selected in the Solution Explorer.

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

1. Open any solution in Visual Studio 2022.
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

The extension registers a `VSCT` command with the parent group `IDM_VS_CTXT_ITEMNODE`, which places the entry directly in the top-level context menu of a file in the Solution Explorer. When the command is invoked, the current selection in the Solution Explorer is retrieved via the `DTE2` automation model, and `notepad++.exe` is launched for each selected file.

## Troubleshooting

| Problem | Solution |
|---|---|
| The menu item does not appear | Make sure the extension is installed and Visual Studio was restarted. Also check that you right-click a **file**, not a project or a solution. |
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
