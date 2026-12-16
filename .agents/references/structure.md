# Estrutura de Battray.sln

- `Battray.Core/Providers/` contém o contrato comum e os provedores Logitech e AULA que usam HidSharp.
- `Battray.Tray/` reúne o ciclo de vida em `TrayContext.cs` e a apresentação em `IconRenderer.cs` e `DeviceIcons.cs`.
- `Battray.Cli/Program.cs` formata os resultados no terminal.
- `Directory.Build.props` centraliza metadados de versão.

Em separado, `assets/IconGen/` gera o ícone do programa. Para prévias da bandeja, consulte `Battray.Tray/Preview.cs`.
