# SPEC-001 — Battray com suporte genérico a dispositivos Bluetooth

| Campo       | Valor                                                                                        |
| ----------- | -------------------------------------------------------------------------------------------- |
| Estado      | `ready-for-agent`                                                                            |
| Prioridade  | Alta                                                                                         |
| Data        | 16/12/2026                                                                                   |
| Plataforma  | Windows 10 e 11 x64, C#, .NET 8, Windows Forms                                               |
| Referências | Logitech LIFT B via Bluetooth LE e fone Bluetooth KD-780                                     |
| Origem      | [dellabeneta/Battray](https://github.com/dellabeneta/Battray) · [Licença MIT](../../LICENSE) |

## 1. Contexto

O [Battray](../../README.md) monitora o Logitech PRO X Superlight 2 por LIGHTSPEED ou USB e o AULA F75 pelo receptor de 2,4 GHz. O [guia de desenvolvimento](../desenvolvimento.md) orienta o cadastro manual de cada provedor na CLI e na bandeja.

## 2. Problema

O provedor Logitech procura os identificadores USB `046D:C547` e `046D:C094`. O LIFT B observado usa Bluetooth LE e apresenta VID/PID `046D:B033`. Adicionar um identificador à lista USB não resolve a diferença de transporte. Hoje cada modelo novo exige alterar e recompilar o programa.

## 3. Solução e evidência

Descobrir dispositivos Bluetooth pelas propriedades PnP do Windows, criar um provedor por dispositivo compatível e compartilhar o catálogo entre CLI e bandeja. Preservar os provedores específicos.

Em 16/12/2026, a consulta com `Get-PnpDeviceProperty` ao LIFT B retornou **70%** na chave `{104EA319-6EE2-4701-BD47-8DDBF425BBE5}`, propriedade `2`, tipo `Byte`. Esse valor é uma observação pontual. Validar em C# a leitura sem elevação, a atualização do valor e o comportamento em repouso e desconexão. A disponibilidade da propriedade em outros dispositivos depende do Windows e do driver.

No KD-780, o Windows informou a categoria `Communication.Headset.Bluetooth` no nó Bluetooth e **100%** na mesma propriedade de bateria do LIFT B, no nó `KD-780 Hands-Free AG` da classe `System`. Ambos compartilham o mesmo `ContainerId`. A leitura de 16/12/2026 é pontual. Validar o percentual atual, sem inferir carregamento. Consultar apenas a classe Bluetooth perderia essa leitura.

## 4. Objetivos

- OBJ-01 e OBJ-02 — Atender ao LIFT B e a periféricos Bluetooth com percentual exposto pelo Windows.
- OBJ-03 e OBJ-04 — Descobrir modelos compatíveis sem cadastro manual e compartilhar o catálogo entre as duas interfaces.
- OBJ-05 e OBJ-06 — Preservar o comportamento original com baixo consumo de CPU e memória.
- OBJ-07 e OBJ-08 — Operar offline e manter a extensibilidade por provedores.

## 5. Histórias de usuário

1. Como usuário, quero detectar o LIFT B automaticamente para dispensar configuração manual.
2. Como usuário, quero descobrir novos periféricos compatíveis para usá-los sem recompilar.
3. Como usuário, quero uma ocorrência por dispositivo físico para evitar ícones repetidos.
4. Como usuário, quero distinguir dois dispositivos do mesmo modelo para acompanhar cada bateria.
5. Como usuário, quero ignorar dispositivos sem suporte para manter a bandeja organizada.
6. Como usuário, quero consultar a carga do mouse para saber quando trocar a pilha.
7. Como usuário, quero acompanhar vários periféricos juntos para dispensar aplicativos de fabricantes.
8. Como usuário, quero reconhecer bateria baixa pela cor para agir antes da descarga.
9. Como usuário, quero ver o carregamento quando informado para acompanhar a recarga.
10. Como usuário, quero distinguir 0% de falha de leitura para evitar uma troca desnecessária.
11. Como usuário, quero atualizar manualmente para consultar o valor mais recente disponível.
12. Como usuário, quero reconhecer desconexões para evitar dados antigos apresentados como atuais.
13. Como usuário, quero retomar a leitura após reconectar para dispensar reinício.
14. Como usuário, quero que os demais dispositivos continuem visíveis quando um entrar em repouso para manter o monitoramento.
15. Como usuário, quero atualizar as leituras ao voltar da suspensão ou hibernação para recuperar o estado atual.
16. Como usuário, quero adicionar e remover periféricos durante a execução para manter a lista atualizada.
17. Como usuário, quero ícones por categoria para identificar cada periférico rapidamente.
18. Como usuário, quero ver nome, carga e estado ao apontar para o ícone para consultar detalhes.
19. Como usuário, quero consultar as baterias pelo terminal para dispensar a interface gráfica.
20. Como usuário, quero iniciar com o Windows para acompanhar as baterias desde o login.
21. Como usuário, quero acessar o menu sem periféricos disponíveis para atualizar ou encerrar o aplicativo.
22. Como usuário do Superlight 2 ou AULA F75, quero manter as leituras atuais para continuar usando meus dispositivos.
23. Como usuário, quero isolar falhas de leitura para acompanhar os demais periféricos.
24. Como usuário, quero executar sem privilégios administrativos para usar minha sessão comum.
25. Como usuário, quero reconhecer meus fones Bluetooth pelo mesmo símbolo de headphone para acompanhar cada bateria sem confundir os perfis de música e chamadas com dispositivos distintos.

## 6. Requisitos funcionais

- **RF-01 — Descoberta.** Enumerar dispositivos Bluetooth presentes, priorizar conectados e usar nome amigável e identidade persistente. Descobrir no início, a cada ciclo periódico e ao retornar da suspensão. Não exigir lista de fabricantes.
  - Agrupar os nós PnP presentes pelo mesmo `ContainerId` válido e não vazio. Para cada dispositivo Bluetooth, procurar a propriedade de bateria também nos nós associados de outras classes, inclusive `System`. Combinar categoria e leitura antes de descartar o dispositivo por falta de percentual. Não depender do nome do modelo ou de textos localizados.
- **RF-02 — Leitura.** Aceitar bytes de 0 a 100 inclusive. Tratar ausência, tipo incorreto, valor inválido, falha de permissão e remoção durante a consulta. Usar `ChargeStatus.Unknown` sem informação confirmada de carregamento.
- **RF-03 — Classificação.** Consultar classe, categoria e dados HID para escolher mouse, teclado, headset, fone ou controle. Usar bateria genérica se a categoria for desconhecida.
  - Criar em `DeviceIcons.cs` um ícone de headphone com arco e duas conchas, legível em 16×16 pixels. Usar o mesmo desenho para headphones, headsets, earbuds e demais fones Bluetooth identificados como áudio pessoal, independentemente do fabricante. Reconhecer a categoria `Communication.Headset.Bluetooth`. A presença de uma saída de áudio isolada não basta para classificar caixas de som como fones. Manter a silhueta nas cores do RF-06 e incluir em `--preview-icons`.
- **RF-04 — Ícones.** Criar um ícone por dispositivo monitorado, atualizar em lugar, indicar falhas temporárias em cinza e remover o ícone dinâmico após desconexão confirmada. Recriar na reconexão. Manter o menu acessível mesmo sem dispositivos. Preservar a recuperação dos provedores originais e liberar ícones ao sair.
- **RF-05 — Atualização.** Consultar a cada 120 segundos e sob demanda por clique esquerdo ou pelo menu. Repetir leituras ausentes a cada 5 segundos por até 12 tentativas rápidas, depois voltar ao ciclo normal. Evitar leituras concorrentes do mesmo dispositivo.
- **RF-06 — Cores.** Usar vermelho de 0 a 20%, amarelo de 21 a 50%, branco de 51 a 100% e cinza sem leitura. Verde tem precedência para carregamento ou carga completa confirmados. O percentual 100 isolado não comprova esses estados.
- **RF-07 — Tooltip.** Mostrar nome, percentual, estado conhecido e horário da última consulta bem-sucedida. Em falha, indicar indisponibilidade e o último horário válido se houver. Respeitar 127 caracteres priorizando identificação, percentual e disponibilidade.
- **RF-08 — CLI.** Descobrir, ler e imprimir uma vez por execução, isolando falhas. Encerrar após a consulta. Preservar a apresentação dos provedores originais. Exemplo para a leitura observada: `LIFT B: 70%`.
- **RF-09 — Deduplicação.** Quando houver identidade física verificável, preferir leitura válida do provedor específico, seguida da genérica e, por último, indisponibilidade. Usar `ContainerId` consistente quando disponível. Nunca consolidar somente por nome, modelo ou fabricante.
- **RF-10 — Operação offline.** Dispensar internet, conta externa, servidor, banco de dados, Logitech Options+ e G HUB.

## 7. Arquitetura

A [CLI](../../Battray.Cli/Program.cs) e a [bandeja](../../Battray.Tray/TrayContext.cs) hoje mantêm listas fixas independentes. O catálogo central substitui ambas.

```mermaid
flowchart TD
  CLI[Battray.Cli] --> Catalog[DeviceCatalog]
  Tray[Battray.Tray] --> Catalog
  Catalog --> Discovery[BluetoothDeviceDiscovery]
  Catalog --> Original[LogitechProvider e AulaProvider]
  Discovery --> Provider[BluetoothBatteryProvider por dispositivo]
  Discovery --> Windows[WindowsDeviceProperties]
  Provider --> Windows
  Windows --> Native[NativeMethods / SetupAPI]
```

| Local proposto         | Responsabilidade                                                        |
| ---------------------- | ----------------------------------------------------------------------- |
| Battray.Core/Devices   | BatteryDevice, DeviceCatalog e DeviceKind compartilhado                 |
| Battray.Core/Discovery | BluetoothDeviceDiscovery e identificação das capacidades                |
| Battray.Core/Windows   | WindowsDeviceProperties e NativeMethods, incluindo liberação de handles |
| Battray.Core/Providers | BluetoothBatteryProvider junto aos provedores existentes                |
| Battray.Tray           | Reconciliar ícones, menu, eventos, cores e horários                     |
| Battray.Cli            | Consumir o catálogo e formatar a leitura única                          |

## 8. Decisões técnicas

1. **DT-01.** Usar interoperabilidade nativa do .NET com SetupAPI. Enumerar com [SetupDiGetClassDevsW](https://learn.microsoft.com/en-us/windows/win32/api/setupapi/nf-setupapi-setupdigetclassdevsw) e `SetupDiEnumDeviceInfo`, obter identidade com `SetupDiGetDeviceInstanceIdW`, consultar a chave da seção 3 com [SetupDiGetDevicePropertyW](https://learn.microsoft.com/en-us/windows/win32/api/setupapi/nf-setupapi-setupdigetdevicepropertyw) e liberar a lista com `SetupDiDestroyDeviceInfoList`. Validar a leitura nativa antes de integrar a interface.
2. **DT-02.** Preservar [IBatteryProvider](../../Battray.Core/Providers/IBatteryProvider.cs), com `Name` e `ReadBattery()` síncrono. Criar uma instância por periférico Bluetooth. Retorno nulo indica leitura indisponível.
3. **DT-03.** Centralizar registro, descoberta, deduplicação e prioridade em DeviceCatalog. Manter [LogitechProvider](../../Battray.Core/Providers/LogitechProvider.cs) e [AulaProvider](../../Battray.Core/Providers/AulaProvider.cs).
4. **DT-04.** BatteryDevice contém Id e Name (string), Kind (DeviceKind), ContainerId (Guid opcional) e Provider (IBatteryProvider). Usar a instância PnP como alternativa de identidade. Mover a categoria hoje definida em [DeviceIcons](../../Battray.Tray/DeviceIcons.cs) para o Core sem dependência de WinForms.
5. **DT-05.** Reutilizar BatteryReading com DeviceName, Percent opcional, Status e Detail opcional. Manter a última leitura bem-sucedida em memória. Preservar detalhes sem percentual dos provedores originais.
6. **DT-06.** Separar descoberta de leitura para permitir consultas individuais sem enumerar novamente o sistema.
7. **DT-07.** Executar descoberta e leitura fora da thread gráfica. Atualizar NotifyIcon na thread gráfica, descartar resultados tardios e impedir sobreposição, corridas e acesso a recursos descartados.
8. **DT-08.** Manter .NET 8 e HidSharp para dispositivos originais. Justificar qualquer dependência nova por impedimento técnico comprovado. Sem alteração de API externa ou esquema de banco.

## 9. Fluxos operacionais

Ao iniciar, a interface solicita o catálogo. O Core enumera dispositivos, identifica capacidades, consolida fontes e devolve descritores. Cada provedor consulta a bateria. A bandeja reconcilia ícones pela identidade e a CLI imprime o resultado e encerra.

```mermaid
stateDiagram-v2
  [*] --> Descoberto
  Descoberto --> Consultando
  Consultando --> Disponivel: leitura válida
  Consultando --> Indisponivel: falha temporária
  Indisponivel --> Consultando: nova tentativa
  Disponivel --> Consultando: atualização
  Disponivel --> Desconectado: desconexão confirmada
  Indisponivel --> Desconectado: desconexão confirmada
  Desconectado --> Descoberto: reconexão
```

## 10. Requisitos não funcionais

Metas propostas para validação, ainda sem medições da versão adaptada.

| ID              | Meta                                                      |
| --------------- | --------------------------------------------------------- |
| RNF-01          | CPU em repouso abaixo de 0,5% de um núcleo em média       |
| RNF-02          | Working set de até 100 MiB em uso normal                  |
| RNF-03          | Interface iniciada em até 2 segundos                      |
| RNF-04          | Descoberta inicial em até 5 segundos em condições normais |
| RNF-05 a RNF-08 | Offline, sem elevação, Windows 10/11 x64 e .NET 8         |
| RNF-09 e RNF-10 | Sem banco de dados e com isolamento de falhas individuais |
| RNF-11          | Validar até dez dispositivos simultâneos                  |
| RNF-12          | Preservar publicação em arquivo único                     |

## 11. Segurança e privacidade

Consultar PnP somente para leitura. Não alterar dispositivos, enviar dados, incluir telemetria, persistir identificadores físicos desnecessários ou registrar endereços Bluetooth completos e números de série. Aplicar as mesmas restrições ao diagnóstico. Usar PowerShell apenas para validação externa. Liberar recursos nativos mesmo em falhas.

## 12. Tratamento de erros

- Com Bluetooth desligado ou lista vazia, manter o menu e repetir a descoberta. Em falha global de enumeração, preservar o catálogo anterior sem apresentar leituras antigas como atuais.
- Ignorar na descoberta inicial periféricos sem propriedade de bateria. Uma leitura ausente em dispositivo conhecido inicia recuperação. Exigir evidência de desconexão ou remoção para descartar o ícone.
- Acesso negado, tipo inesperado e percentual inválido afetam apenas a leitura correspondente. Emitir diagnóstico sem identificadores sensíveis.
- Se o dispositivo desaparecer durante a leitura, encerrar a consulta com segurança. Retomar a descoberta após suspensão e ignorar resultados posteriores ao encerramento.

## 13. Estratégia de testes

Validar pela CLI e pela bandeja. Reservar testes internos para regras determinísticas de interpretação, classificação e deduplicação, evitando simular toda a API nativa.

| ID    | Cenário                                                                       | Resultado esperado                                                                                                           |
| ----- | ----------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- |
| CT-01 | Iniciar com LIFT B conectado                                                  | Descoberta automática                                                                                                        |
| CT-02 | Consultar pela CLI                                                            | Percentual coincide com o Windows                                                                                            |
| CT-03 | Consultar pela bandeja                                                        | Mesmo valor da CLI em condições equivalentes                                                                                 |
| CT-04 | Conectar após iniciar                                                         | Ícone criado automaticamente                                                                                                 |
| CT-05 | Desligar mouse                                                                | Indisponibilidade ou remoção conforme estado confirmado                                                                      |
| CT-06 | Religar mouse                                                                 | Monitoramento retomado                                                                                                       |
| CT-07 | Suspender e retomar                                                           | Nova descoberta e atualização                                                                                                |
| CT-08 | 0%                                                                            | Zero visível em vermelho                                                                                                     |
| CT-09 | 20%                                                                           | Vermelho                                                                                                                     |
| CT-10 | 21%                                                                           | Amarelo                                                                                                                      |
| CT-11 | 50%                                                                           | Amarelo                                                                                                                      |
| CT-12 | 51%                                                                           | Branco                                                                                                                       |
| CT-13 | Carregamento confirmado                                                       | Verde                                                                                                                        |
| CT-14 | Sem percentual                                                                | Nenhum valor inventado                                                                                                       |
| CT-15 | Dois dispositivos do mesmo modelo                                             | Identidades distintas                                                                                                        |
| CT-16 | Múltiplas interfaces com identidade física comum                              | Um dispositivo                                                                                                               |
| CT-17 | Bluetooth desativado                                                          | Aplicação funcional                                                                                                          |
| CT-18 | Atualizações manuais repetidas                                                | Sem sobreposição ou travamento                                                                                               |
| CT-19 | Superlight 2                                                                  | Comportamento original preservado                                                                                            |
| CT-20 | AULA F75                                                                      | Comportamento original preservado                                                                                            |
| CT-21 | Um provedor falha                                                             | Demais dispositivos seguem disponíveis                                                                                       |
| CT-22 | Execução prolongada                                                           | Sem acúmulo de handles ou ícones                                                                                             |
| CT-23 | Sessão sem elevação                                                           | Leitura disponível                                                                                                           |
| CT-24 | Sair durante consulta                                                         | Recursos liberados e resultados tardios ignorados                                                                            |
| CT-25 | Nenhum dispositivo                                                            | Menu acessível                                                                                                               |
| CT-26 | Duas fontes para a mesma identidade                                           | Leitura específica válida ou alternativa genérica                                                                            |
| CT-27 | Gerar a prévia com `--preview-icons` e conferir o headphone na bandeja        | Arco e conchas reconhecíveis em 16×16, com as cores do RF-06 para cada estado e sem substituir o ícone pela bateria genérica |
| CT-28 | Conectar KD-780 com perfis estéreo e mãos livres, bateria apenas no nó System | Uma linha na CLI e um ícone de headphone, com o percentual PnP atual e sem inferir carga completa                            |
| CT-29 | Alternar entre música e chamadas com LIFT B e KD-780 conectados               | Um ícone por dispositivo, mouse e headphone distintos, sem duplicação por perfil                                             |
| CT-30 | Comparar headphones, headsets, earbuds, outros fones Bluetooth e caixa de som | Todos os fones usam o mesmo desenho. A caixa de som não recebe o ícone de headphone                                          |

Homologar com LIFT B e KD-780. Comparar Configurações Bluetooth do Windows, propriedade PnP, CLI e bandeja no mesmo ciclo. Registrar modelos indisponíveis para validação física.

## 14. Critérios de aceite

- [ ] Validar o ícone de headphone em 16×16 na prévia e na bandeja, inclusive com bateria baixa e leitura indisponível.
- [ ] Detectar LIFT B e exibir o valor do Windows sem elevação nem Logitech Options+.
- [ ] Descobrir novos dispositivos compatíveis sem recompilação e distinguir ausência de 0%.
- [ ] Recuperar conexões, consolidar interfaces identificáveis e manter acesso ao menu.
- [ ] Validar atualizações manual e periódica, inicialização com Windows e retorno da suspensão.
- [ ] Compartilhar catálogo no Core sem dependência de WinForms, preservando contrato e provedores.
- [ ] Encapsular interoperabilidade nativa sem executar PowerShell em produção.
- [ ] Compilar em Release e publicar os dois executáveis em arquivo único.
- [ ] Homologar LIFT B e KD-780, confirmar leitura entre classes PnP e um único ícone por fone físico, registrar limitações e medir consumo e recursos nativos.
- [ ] Atualizar README e preservar licença e copyright.

## 15. Plano de implementação

| Etapa | Entrega                                          | Depende de | Complexidade |
| ----- | ------------------------------------------------ | ---------- | ------------ |
| 1     | Preparar versão pessoal e validar build original | —          | Baixa        |
| 2     | Confirmar leitura do LIFT B em C# sem elevação   | 1          | Média        |
| 3     | Implementar descoberta e provedor Bluetooth      | 2          | Média        |
| 4     | Centralizar catálogo e integrar CLI              | 3          | Média        |
| 5     | Integrar catálogo dinâmico à bandeja             | 4          | Média        |
| 6     | Classificar periféricos e desenhar ícones        | 5          | Baixa        |
| 7     | Tratar reconexão, repouso e duplicidade          | 5          | Média        |
| 8     | Validar consumo, regressões e publicação         | 6 e 7      | Média        |
| 9     | Atualizar documentação                           | 8          | Baixa        |

O primeiro marco é a leitura real pela CLI na etapa 4. O segundo é o uso diário na bandeja após as etapas 6 e 7. A primeira versão pessoal fica pronta após a validação e a documentação.

## 16. Fora de escopo

- HID++ específico para LIFT B, novos protocolos proprietários, GATT direto e alterações de firmware ou configuração do hardware.
- Linux, macOS, monitoramento remoto, aplicação web, nuvem, banco, Grafana, Prometheus e MCP.
- Histórico persistente, estimativa de autonomia, alertas, notificações, configurações e temas personalizados.
- Atualização automática, instalador MSI e assinatura digital.

## 17. Riscos e mitigação

| Risco                                     | Impacto | Mitigação                                                  |
| ----------------------------------------- | ------- | ---------------------------------------------------------- |
| Percentual em cache                       | Médio   | Indicar horário da consulta e testar reconexão             |
| Propriedades variáveis entre dispositivos | Alto    | Isolar leitura nativa e validar tipos                      |
| Bateria ausente no Windows                | Médio   | Permitir provedores futuros                                |
| Interfaces duplicadas                     | Médio   | Usar identidade física verificável                         |
| Categoria incorreta                       | Baixo   | Usar ícone genérico                                        |
| Interoperabilidade nativa falhar          | Alto    | Validar primeiro pela CLI                                  |
| Vazamento gráfico                         | Médio   | Descartar ícones e handles e medir em execução prolongada  |
| Divergência do original                   | Médio   | Manter referência ao projeto de origem e mudanças isoladas |

## 18. Referências

Consultar o [guia local](../desenvolvimento.md), o [projeto de origem](https://github.com/dellabeneta/Battray) e as referências de código e da Microsoft nas seções 7 e 8.
