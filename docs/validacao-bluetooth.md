# Validação da SPEC-001 em 16/12/2026

Amostra local no Windows x64, versão 0.2.0-preview.1, com LIFT B e KD-780. Os percentuais são observações pontuais e podem vir do cache do Windows.

## Publicação e leitura

Na raiz do projeto, com o SDK .NET instalado, execute no PowerShell.

```powershell
dotnet publish Battray.Tray -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o dist
dotnet publish Battray.Cli -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o dist
.\dist\Battray-cli.exe
```

A publicação produziu um arquivo por aplicativo, com dependência do runtime .NET 8 (Desktop para a bandeja). A primeira consulta C# via SetupAPI sem privilégios administrativos enumerou 245 nós presentes e obteve 70% no mouse e 100% no fone, valores também observados via PnP. O fone informou a bateria pela classe System. Em consulta posterior a CLI publicada terminou em 696 ms e apresentou uma linha para cada periférico, com 70% no LIFT B e 90% no KD-780. Os provedores do Superlight 2 e do AULA F75 indicaram ausência de resposta.

## Interface e recuperação

- A verificação temporária em WinForms encontrou dois objetos `NotifyIcon` com 70% e 90%, nome e horário. Após 15 comandos de atualização, os objetos eram os mesmos. A nova tentativa preservou o horário das leituras válidas. O temporizador periódico estava configurado para 120.000 ms.
- A simulação de dez descritores com nomes longos preservou 0% em dicas de até 127 caracteres. Sem dispositivos, o menu continuou acessível. Ao chamar `ExitThread` durante a atualização, o total de ícones chegou a zero.
- A classificação atribuiu Mouse ao LIFT B e Headphone ao KD-780. Foram conferidos a prévia visual e os limites das cores. As verificações determinísticas cobriram 0%, percentual inválido, desconexão e troca de nós disponíveis.

## Medições da bandeja

O processo publicado atingiu `WaitForInputIdle` em 502 ms. Esse indicador mede a disponibilidade da fila de mensagens. A primeira pintura do ícone e a descoberta isolada não foram cronometradas. Após aguardar quatro segundos, coletamos o working set, a contagem de handles do processo e o tempo de CPU a cada cinco segundos.

| Métrica | Observação em 130,44 segundos |
| --- | --- |
| CPU média de um núcleo | 625 ms de CPU em 130,44 s, equivalentes a 0,479% |
| Working set | 50,84 MiB no início, pico amostrado de 57,03 MiB, 55 MiB ao final |
| Handles | 383 no início, mínimo de 380, pico de 407 após o ciclo periódico, 405 ao final |

A média de CPU ficou próxima da meta de 0,5%. A janela incluiu uma atualização periódica e terminou com 22 handles a mais que no início. É preciso acompanhar vários ciclos para avaliar se há acúmulo de recursos.

Em uma verificação WinForms separada, 60 atualizações manuais sequenciais mantiveram os mesmos dois objetos de ícone. A cada dez atualizações, a contagem de handles foi de 399, 396, 396, 397, 397 e 397.

## Pendências de homologação física

Repetir em Windows 10 e 11 com o Superlight 2 e o AULA F75 disponíveis. Cobrir suspensão e retomada, repouso, desconexão e reconexão reais, alternância entre chamadas e música, inicialização com o Windows e comparação simultânea com Configurações Bluetooth. Verificar as cores do fone na bandeja com bateria baixa e ausência de leitura. Ainda faltam dez dispositivos físicos simultâneos e execução prolongada.
