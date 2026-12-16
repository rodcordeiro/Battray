# Execução

Na bandeja, `Program.Main` processa `--preview`, `--preview-icons` e `--demo` antes do mutex de instância única. O caminho normal inicia `Application.Run(new TrayContext())`.

`TrayContext` reconcilia ícones por identidade após consultar o catálogo. A atualização ocorre a cada dois minutos, ao retomar da suspensão ou por comando do usuário. O temporizador de nova tentativa consulta apenas os ausentes em intervalos de cinco segundos. Preserve a execução de `ReadBattery` fora da thread da interface via `Task.Run`.

A opção de iniciar com o Windows altera o Registro do usuário atual. A CLI percorre os provedores uma vez e encerra.
