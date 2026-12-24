# Plano de corte no Venda ERP

Aplicativo para serralheria que mostra como cortar as barras desperdiçando o mínimo, e que roda dentro do Venda ERP. Feito em ASP.NET Razor, C#, Angular, SVG e MongoDB, a partir do modelo oficial de telas customizadas.

**Veja o projeto sendo feito, do código ao app no ar:** https://youtu.be/KGz8GxfBb7g

![Plano de corte de um portão](docs/2-plano.png)

## O que ele faz

- **Trabalhos** (`/`): portão, grade, escada e corrimão desenhados em SVG, com as barras, a sobra e a economia de cada um.
- **Plano**: cada barra em escala, com os pedaços na ordem do corte e a espessura do disco. Toque em um pedaço para ver onde ele fica na peça.
- **Montar** (`/Trabalho`): informe largura, altura e espaço. O desenho muda na hora e a lista de peças sai pronta.
- **Sobras** (`/Sobras`): as pontas que ainda servem ficam na prateleira, e o próximo plano usa elas primeiro.
- **Oficina** (`/Oficina`): uma medida por vez, bem grande, para usar no celular ao lado da serra.
- **Folha**: plano em A4, com um quadrado para marcar cada corte.

![Trabalhos](docs/1-trabalhos.png)

![Montar um portão](docs/3-montar.png)

![Modo oficina](docs/4-oficina.png)

O plano nunca usa mais barras que o corte na ordem da lista. A mesma sobra não entra em dois trabalhos, e o plano que começou a ser cortado não muda mais. Cortes em 45 graus entram pela medida maior da peça. O preço é o custo do produto no cadastro, por barra de 6 m. Clientes e produtos vêm do ERP, só para leitura.

## Os pedidos feitos ao Claude

Estão todos em [PROMPTS.md](PROMPTS.md), com data, hora e o texto inteiro.

## Não altere a conexão com o banco

Deixe como estão:

- `App/VendaERP.Core/_Helpers/NAO_ALTERAR_DBSettings.cs`
- a pasta `App/VendaERP.Core/Security/` e o arquivo `App/GlobalData.cs`, que o painel troca sozinho no envio
- as linhas do `App/Program.cs` que registram `DBSettings`, `ConexoesPorLicenca`, `DBAccess` e `LicencaMiddleware`

Dentro do ERP, o aplicativo recebe a conexão da licença de quem abriu, e cada cliente usa a própria base. Se você mudar esses trechos, o aplicativo não grava.

## Ver com dados de exemplo

Não precisa de banco de dados. Instale o SDK do .NET 8 ou mais novo e rode:

```powershell
$env:DADOS_DE_EXEMPLO = '1'
dotnet watch --project App
```

Se você só tem uma versão mais nova do .NET, rode antes `$env:DOTNET_ROLL_FORWARD = 'Major'`.

O Razor abre a página, e o Angular desenha a tela. Para mudar a tela, edite a pasta `front` e gere de novo (precisa do Node.js):

```powershell
cd front
npm install
npm run build
```

O resultado vai para `App/wwwroot/front`.

## Ligar na sua conta de teste

1. Copie `App/appsettings.Local.exemplo.json` para `App/appsettings.Local.json` e preencha com os dados da sua **conta de teste**, que você cria no Painel do Parceiro.
2. Rode sem a variável `DADOS_DE_EXEMPLO`.

O git já ignora o `appsettings.Local.json`. Ele fica só no seu computador: não envie para o GitHub e não inclua no .zip do projeto.

## Testes

Não precisam de banco de dados. Compile o aplicativo primeiro, porque os testes usam um arquivo gerado nessa etapa:

```powershell
dotnet build App
dotnet run --project Testes
```

## Onde está cada coisa

| Pasta ou arquivo | Conteúdo |
|---|---|
| `front/src/app` | Telas em Angular: trabalhos, plano, montar, sobras, oficina e folha |
| `App/Views` | Páginas Razor que abrem o Angular |
| `App/Controllers` | Rotas dos trabalhos, das sobras e da oficina |
| `App/Services` | Cálculo do corte (`Otimizador.cs`), regras da oficina e gravação no banco |
| `App/VendaERP.Core` | Parte do modelo oficial, não altere |
| `Testes` | Testes das regras |

O primeiro commit é o modelo oficial e o segundo é o plano de corte. A diferença entre os dois mostra tudo o que foi programado.

## Colocar no ar

1. No Painel do Parceiro, abra **Marketplace, Projetos** e crie o projeto. O nome só aceita letras, sem acento.
2. Envie o código em um arquivo `.zip` que leve só a pasta `App`, dentro de uma pasta com o nome do projeto, sem `bin`, `obj` e `appsettings.Local.json`. As outras pastas do repositório ficam de fora: a análise reprova o envio com outro arquivo de projeto além do `App.csproj`.
3. Cadastre o aplicativo, com preço, descrição, imagens e lugar no menu.
4. Aguarde a homologação, que leva até 24 horas.
5. Inclua o aplicativo no plano e marque na licença do cliente.

Quer criar o seu? https://devs.vendaerp.com.br

Todos os dados das imagens são fictícios.
