# Mudança e validação

1. Implemente `IBatteryProvider` no Core. Documente particularidades do protocolo e limites de espera.
2. Registre o provedor em `Battray.Core/Devices/DeviceCatalog.cs` para os dois clientes. Verifique o tipo de ícone conforme o [guia de desenvolvimento](../../docs/desenvolvimento.md).
3. No Windows com SDK .NET 8, rode `dotnet build Battray.sln` e `dotnet run --project Battray.Cli`. Confira a saída com o dispositivo conectado e desconectado.
4. Rode `dotnet run --project Battray.Tray`. Confira atualização manual, ausência de leitura e recuperação após reconexão. Encerre pelo menu.

Para conferir somente o desenho, use `dotnet run --project Battray.Tray -- --preview <pasta>` com uma pasta de saída dedicada.
