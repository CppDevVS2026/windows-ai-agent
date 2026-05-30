# GTA V Mod Tools — DLL Decompiler & Compiler

A native Windows 10 tool for decompiling and compiling GTA V mod script DLLs.  
**Zero external dependencies** — built entirely with components that ship with Windows 10.

![Windows 10](https://img.shields.io/badge/Windows-10%2F11-0078D4?logo=windows)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4)
![License](https://img.shields.io/badge/license-MIT-green)

## Features

### DLL Decompiler
- Load any .NET assembly (.dll/.exe) and browse its structure
- **Type tree** — namespaces, classes, structs, enums, interfaces with all members
- **C# reconstruction** — generates compilable C# source from assembly metadata
- **IL disassembly** — full bytecode disassembly with resolved tokens (methods, types, strings)
- **Assembly info** — version, references, attributes, type listing
- Save individual types or full assembly decompilation to .cs files

### Script Compiler
- Built-in code editor with **C# syntax highlighting** (dark theme)
- Compile C# scripts to .dll or .exe using the native `CSharpCodeProvider`
- **GTA V mod templates** — Basic Script, Vehicle Spawner, Teleporter, Weapon Manager
- Configurable assembly references (add ScriptHookVDotNet, etc.)
- Detailed error/warning output with line numbers

### Modding Guide
- Quick reference for GTA V modding setup
- ScriptHookV / ScriptHookVDotNet installation steps
- Key classes and common patterns

## Native Windows 10 Components Used

| Component | Purpose |
|-----------|---------|
| `csc.exe` (.NET Framework 4.x) | Builds the tool itself |
| `System.Reflection` | Reads DLL metadata and IL bytecode |
| `System.Reflection.Emit.OpCodes` | Decodes IL opcodes |
| `Microsoft.CSharp.CSharpCodeProvider` | Compiles C# scripts at runtime |
| `System.Windows.Forms` | GUI (dark-themed) |
| `System.Drawing` | Graphics and syntax highlighting |
| `System.CodeDom.Compiler` | Compilation infrastructure |

## Build

No Visual Studio or .NET SDK required. Just run:

```bat
build.bat
```

This uses `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` which ships with every Windows 10/11 installation.

Output: `bin\GtaVModTools.exe`

## Usage

### Decompiling a DLL
1. Launch `GtaVModTools.exe`
2. Click **Load DLL** and select a .NET DLL (e.g., a ScriptHookVDotNet mod)
3. Browse the type tree on the left
4. View reconstructed C# source and IL disassembly on the right
5. Save individual or full decompilation with the Save buttons

### Compiling a Mod Script
1. Switch to the **Compiler** tab
2. Write C# code or load a template from the dropdown
3. Set the output path and any additional references (`;`-separated)
4. Click **COMPILE**
5. Copy the output .dll to your GTA V `scripts/` folder

### Adding ScriptHookVDotNet References
To compile mods that use the GTA V API:
1. Download `ScriptHookVDotNet3.dll` from the [ScriptHookVDotNet releases](https://github.com/scripthookvdotnet/scripthookvdotnet/releases)
2. In the **Refs** field, enter the full path: `C:\path\to\ScriptHookVDotNet3.dll`
3. Uncomment the `using GTA;` lines in your script

## Requirements

- Windows 10 or 11 (any edition)
- .NET Framework 4.x (pre-installed on Windows 10/11)

## For GTA V Modding

You'll also need:
- [ScriptHookV](http://www.dev-c.com/gtav/scripthookv/) — core hook
- [ScriptHookVDotNet](https://github.com/scripthookvdotnet/scripthookvdotnet) — C# API
- GTA V (obviously)

## License

MIT License — see [LICENSE](LICENSE) for details.
