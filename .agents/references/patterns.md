# Contrato de leitura

Em [IBatteryProvider.cs](../../Battray.Core/Providers/IBatteryProvider.cs), `ReadBattery()` distingue três casos.

- Retorno nulo indica dispositivo ausente ou sem resposta.
- Um `BatteryReading` com `Percent` nulo ainda pode trazer informações. A CLI usa `Detail` ou mostra `?`.
- Uma porcentagem igual a zero é uma leitura válida. Mantenha o estado de carga em `ChargeStatus` separado do nível.

Ao adicionar um estado, confira a tradução no terminal e a apresentação na bandeja.
