# Layout do Agenda Boa em .NET MAUI (só as telas, sem lógica)

Telas: Início, Gestão, Pedidos (2 abas), Agenda (lista + calendário), Financeiro,
Clientes, Catálogo de serviços, Catálogo de peças, Peças & serviços e o menu lateral.

## Passo a passo
1. No Visual Studio: Arquivo > Novo > Projeto > "Aplicativo .NET MAUI".
   Dê o nome **AgendaBoaApp** (o nome é importante: os arquivos usam o namespace AgendaBoaApp).
2. No projeto novo, APAGUE: `MainPage.xaml`, `AppShell.xaml` e `App.xaml` (e os .cs de cada um).
3. Copie para dentro do projeto as pastas e arquivos deste zip, aceitando substituir:
   - `App.xaml`, `App.xaml.cs`, `AppShell.xaml`, `AppShell.xaml.cs`
   - pasta `Controls`
   - pasta `Views`
   - `Resources/Styles/Tema.xaml`
   (Não mexa nos arquivos Colors.xaml e Styles.xaml que já vêm no projeto.)
4. Rode (F5). Se aparecer erro de namespace, confira se o nome do projeto é AgendaBoaApp.

Observação: os ícones são emojis, para você não precisar baixar imagens.
Depois, quando quiser a lógica (banco SQLite, PDF), é só pedir.
