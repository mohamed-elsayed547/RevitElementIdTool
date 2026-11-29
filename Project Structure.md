├── RevitElementIdDockPanePlugin.cs   # Navisworks DockPanePlugin entry point & WinForms/WPF ElementHost
├── RevitElementIdPaneView.xaml       # WPF user interface layout
├── RevitElementIdPaneView.xaml.cs    # UI event handlers, document lifecycle & selection sync
├── RevitElementIdService.cs          # Hierarchy ID extraction, single-pass native Search & Clipboard helper
├── RevitElementIdTool.csproj         # Multi-version MSBuild configuration (2024–2027)
├── build_package.bat                 # Automated multi-version build & ZIP packager
└── installer/
    └── install.bat                   # One-click deployment script to Navisworks Plugins folders
