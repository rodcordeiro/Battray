# Battray

Aplicativo Windows em C# e .NET 8. A bandeja WinForms e a CLI compartilham o catálogo Bluetooth e HID em `Battray.Core/Devices/DeviceCatalog.cs`. Entradas em `Battray.Tray/Program.cs` e `Battray.Cli/Program.cs`.

## Como usar este contexto

| Tarefa | Referência |
| --- | --- |
| Localizar módulos, fluxos e riscos | [Índice](.agents/references/index.md) |
| Alterar ou validar uma leitura | [Convenções](.agents/references/conventions.md) |
| Integrações HID | `$nero` → `references/guidelines/api-guidelines.md` apenas para contratos e validação de integrações |

## Regras rápidas

- Isole o protocolo no Core e confira os dois consumidores ao alterar um provedor.
- Para mudanças de código, execute `dotnet build Battray.sln` e informe quais dispositivos foram testados.

## Skills

Use `$nero` para contexto operacional e `$nero-code-graph` para chamadas, imports e caminhos entre símbolos.
