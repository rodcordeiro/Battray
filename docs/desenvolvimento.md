# Guia de desenvolvimento

**Português** · [English](development.md)

## Organização

| Pasta | Conteúdo |
|---|---|
| `Battray.Core` | catálogo, descoberta PnP e provedores |
| `Battray.Tray` | aplicativo de bandeja (WinForms) |
| `Battray.Cli` | versão de terminal |
| `assets` | ícone do programa e o gerador dele (`IconGen`) |

A versão, a empresa e os direitos autorais dos executáveis ficam em `Directory.Build.props`.

## Adicionar um dispositivo

Para Bluetooth, consulte `Windows/WindowsDeviceProperties.cs` e `Discovery/BluetoothDeviceDiscovery.cs` no Core. A SetupAPI consulta nós presentes de todas as classes. O KD-780 informa a categoria em Bluetooth e a bateria em System. Agrupe pelo `ContainerId` válido ou use a instância como alternativa. Mantenha identificadores físicos fora dos logs.

Para um protocolo específico, implemente `IBatteryProvider` e registre-o em `Devices/DeviceCatalog.cs` para os dois clientes. Retorne null para leitura indisponível. Preserve zero como percentual válido. Confira a CLI e a bandeja seguindo o [relatório de validação](validacao-bluetooth.md).

## Leitura do Superlight 2

O mouse usa o protocolo HID++ 2.0 da Logitech, com relatórios `0x11` de 20 bytes:

1. A função 0 do recurso raiz informa em que índice está o recurso `0x1004` (Unified Battery).
2. A função 1 desse recurso devolve a porcentagem e o status de carga.

O índice do dispositivo é `1` pelo receptor e `0xFF` pelo cabo. Cada pedido usa um *software id* diferente. Sem isso, uma resposta atrasada pode ser confundida com a do pedido seguinte e gerar uma porcentagem errada.

Para ver as mensagens trocadas com o mouse:

```powershell
$env:BATTRAY_DEBUG = '1'
dotnet run --project Battray.Cli
```

## Ícones

Os ícones da bandeja são desenhados em uma grade de 16×16, porque é esse o tamanho deles com a tela em 100% de escala. Para gerar uma imagem com todos os estilos e estados:

```powershell
dotnet build Battray.Tray
.\Battray.Tray\bin\Debug\net8.0-windows\Battray.exe --preview-icons preview
```

Para gerar de novo o ícone do programa, rode `dotnet run` dentro de `assets/IconGen`.

## Antes de publicar

Feche o Battray que estiver aberto, porque o Windows não deixa sobrescrever um executável em uso. A compilação também deixa uma cópia do programa em `Battray.Tray/bin/Release`; crie atalhos apenas para a versão da pasta `dist`.
