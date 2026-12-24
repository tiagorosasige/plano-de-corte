# Plano de corte

App para serralheria: a pessoa digita as peças de um portão ou de uma grade e o app mostra como cortar as barras com o mínimo de desperdício.

## Estrutura

- `front/`: Angular novo.
- `App/`: ASP.NET (.NET 8) com o modelo de telas do Venda ERP.

O Razor abre a página e o Angular cuida da tela. Depois de mudar o `front/`, rode `npm run build` dentro dele: a saída vai para `App/wwwroot/front`, com nomes fixos.

- `Testes/`: testes sem banco e sem pacotes. Rode com `dotnet run --project Testes`; sai com erro se algo falhar.

## Regras

### Escopo

- Trabalhe somente dentro desta pasta (`plano-de-corte`).
- Não altere nada em `App/VendaERP.Core/` (inclui `Security/`) nem o arquivo `App/GlobalData.cs`.
- Em `App/Program.cs`, não altere as linhas de `DBSettings`, `ConexoesPorLicenca`, `DBAccess` e `LicencaMiddleware`.
- Não abra o `appsettings.Local.json` nem nenhum `appsettings.json`, nem a cópia que fica em `App/bin/`. Isso inclui busca de conteúdo que possa exibir trechos dele.

### Execução

- O app já está rodando com `dotnet watch` na porta 5210. Não inicie outra instância.
- Não abra navegador. A página já fica aberta ao lado.

### Alterações

- Altere arquivos pela edição normal, nunca por script no terminal.
- Não instale pacotes nem baixe programas.

### Cálculo

- Roda no servidor, em C# (`App/Services/Otimizador.cs`), separado por perfil de aço.
- O resultado nunca pode usar mais barras que o corte na ordem da lista.
- As pontas da prateleira (`App/Services/Oficina.cs`) são usadas antes de abrir barra nova, e só entram nela quando o trabalho é marcado como cortado.

### Visual

- Identidade de oficina de serralheria: fundo cinza bem claro, aço escovado em grafite e laranja de solda só para destaque.
- Sem degradê.
- Números grandes, legíveis de longe. Aproveite a largura da tela no computador.
- Fonte Inter, de `front/public/fontes`.

### Dados

- Em desenvolvimento, com `DADOS_DE_EXEMPLO=1`, os dados ficam somente na memória.
- Fora disso, grave no banco do ERP pelo `DBAccess`, só nas coleções `PlanoCorte*`. Clientes e produtos são somente leitura.
- A mesma sobra nunca entra em dois trabalhos; a reserva é indivisível (`IOficinaStore.TrocarReserva`).
- Plano que já começou a ser cortado não muda mais.
- Datas sempre no horário de Brasília (`App/Services/Relogio.cs`).
