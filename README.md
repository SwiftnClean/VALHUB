# @ＶＴー Sωıft's | VALHUB v1.2

A modern Windows Forms application featuring a clean tabbed interface with Valorant weapon database.

## Features

- **Clean OCD Tabs**: Main, Weapons, Misc, Help
- **Valorant Weapons Database**: Complete weapon collection with icons
- **Buy Menu Style Layout**: Inspired by Valorant's in-game buy menu
- **Modern Dark Theme**: Discord-inspired color scheme
- **Responsive Design**: Clean and professional interface

## Requirements

- Windows 10 or later
- .NET 6.0 Runtime or SDK
- Visual Studio 2022 (recommended for development)

## Building the Application

### Option 1: Using .NET CLI
```bash
dotnet build --configuration Release
```

### Option 2: Using the Build Script
Double-click `build.bat` to automatically build the project.

### Option 3: Using Visual Studio
1. Open `VALHUB.csproj` in Visual Studio 2022
2. Build → Build Solution (Ctrl+Shift+B)
3. Run the application (F5)

## Project Structure

```
VALHUB v1.2/
├── src/
│   └── images/
│       └── icons/          # Valorant weapon icons
├── VALHUB.csproj          # Project file
├── Program.cs             # Application entry point
├── MainForm.cs            # Main form with tabbed interface
├── build.bat              # Build script
└── README.md              # This file
```

## Weapon Categories

- **Sidearms**: Classic, Shorty, Frenzy, Ghost, Sheriff
- **SMGs**: Stinger, Spectre
- **Shotguns**: Bucky, Judge
- **Rifles**: Bulldog, Guardian, Phantom, Vandal
- **Sniper Rifles**: Marshal, Outlaw, Operator
- **Machine Guns**: Ares, Odin
- **Melee**: Knife

## Installation

1. Download or clone this repository
2. Ensure .NET 6.0 is installed
3. Run `build.bat` or build using Visual Studio
4. Execute the generated `.exe` file

## Usage

1. Launch the application
2. Navigate between tabs: Main, Weapons, Misc, Help
3. In the Weapons tab, browse through weapon categories
4. Click on weapon icons for interaction (hover effects included)

## Author

Created by @ＶＴー Sωıft

## Version

1.2.0 - August 2025
