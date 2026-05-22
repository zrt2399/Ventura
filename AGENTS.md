# AI Agent Guidelines
Welcome to the Ventura project workspace. When acting as an AI programming assistant or agent working on this repository, please strictly adhere to the following guidelines:
## Project Context
**Ventura** is a modern, cross-platform network and serial communication debugging tool built with **C# 13 / .NET 10** and **Avalonia UI**.
## Architecture & Project Structure
The solution is primarily divided into a core shared project (Ventura) and platform-specific head projects backing the multi-target capabilities. 
### 1. Core Logic & UI (Ventura/)
This is the main library and shared code for the application, following a strict **MVVM (Model-View-ViewModel)** architecture:
*   **Models** (Ventura/Models/Communication/): Contains the underlying protocol abstractions and business logic.
    *   CommunicationBase.cs: Base abstract layer.
    *   Implementations: TcpClientChannel, TcpServerChannel, UdpClientChannel, UdpServerChannel, SerialPortChannel. The latter is backed by System.IO.Ports.
*   **ViewModels** (Ventura/ViewModels/): Reactive data layer powered by CommunityToolkit.Mvvm and PropertyChanged.Fody for implicit INotifyPropertyChanged weaving.
    *   MainViewModel.cs acts as the root shell, managing active connection sessions (tabs) and theme settings (wrapping the Synthora theme system).
    *   SessionViewModel.cs encapsulates an active connection's state, data binding to its respective view.
*   **Views** (Ventura/Views/): Contains the Avalonia .axaml files.
    *   MainView.axaml & MainWindow.axaml: Application shell layout.
    *   SessionView.axaml (in Views/Sessions/): Displays individual session controls, logs, and I/O input elements, using components like Avalonia.AvaloniaEdit for terminal-like displays.
### 2. Platform Heads
These projects act as the entry point for different platforms, initializing Avalonia and bootstrapping the core Ventura project:
*   **Ventura.Desktop**: Windows, Linux, and macOS execution.
*   **Ventura.Android**: Android target via .NET for Android.
*   **Ventura.iOS**: iOS target via .NET for iOS.
*   **Ventura.Browser**: WebAssembly (WASM) target running directly in the browser.
## Key Dependencies & Ecosystem
- **Avalonia UI**: For cross-platform rendering bindings.
- **CommunityToolkit.Mvvm**: Used for [RelayCommand], [ObservableProperty], messaging, etc.
- **Avalonia.AvaloniaEdit**: Provides the code/text editor surface for logs.
- **Synthora**: Handles UI custom styling and density logic.
- **Material.Icons.Avalonia**: Provides application iconography.
- **Microsoft.Extensions.DependencyInjection**: Used for inversion of control and locator patterns.
## Coding Rules
1. **Understand Bindings**: Always verify .axaml <Design.DataContext> and view-model layouts before altering UI structure. Be careful with DataTemplates (e.g. ViewCacheTemplate).
2. **Nullable Reference Types**: The project enables nullable reference types (<Nullable>enable</Nullable>). Ensure proper null-handling (using ? and !).
3. **Fody Property Weaving**: Avoid manually invoking OnPropertyChanged(); instead rely on .Fody weaving plugins configured in FodyWeavers.xml or source generators ([ObservableProperty]).
4. **Cross-Platform Constraints**: Direct OS-specific APIs should be avoided in the Ventura core project. If a native API is required, define an interface in the core project and implement it in the respective platform heads via dependency injection.
5. **Avalonia XAML namespaces**: Be cautious with XAML schemas (e.g., xmlns:x, xmlns:vm, xmlns:i) before modifying structures.
## Final and Absolute Requirement
**CRITICAL REQUIREMENT:**
All modifications or code generations must compile successfully before completing the task. Always run a build to verify compilation when editing multiple files or critical control structures.
Do not add a newline character at the end of the edited file.
