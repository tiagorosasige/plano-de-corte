# Pedidos feitos ao Claude

Cada pedido digitado no VS Code para criar este projeto, na ordem, com a data e a hora do envio e o texto inteiro.

## Pedido 1, 19/12/2026 às 14:10:28

Leia a pasta plano-de-corte. Ela tem o modelo de telas do Venda ERP e, em front, um Angular novo. Vamos fazer um app para serralheria: a pessoa digita as peças de um portão ou de uma grade, e o app mostra como cortar as barras desperdiçando o mínimo. Me explique em poucas linhas como você faria. Ainda não programe.

## Pedido 2, 19/12/2026 às 14:11:33

Crie um CLAUDE.md com as regras. Trabalhe só nesta pasta. Não altere a pasta VendaERP.Core, nem as linhas DBSettings e DBAccess do Program.cs. Não abra o appsettings.json. O app já roda com dotnet watch na porta 5210, então não inicie outro. Não abra navegador, a página já fica aberta aqui ao lado. Mude os arquivos pela edição normal, sem script no terminal. Não instale pacotes nem baixe programas. Com DADOS_DE_EXEMPLO=1, em desenvolvimento, os dados ficam só na memória.

## Pedido 3, 19/12/2026 às 14:12:20

Agora ligue o Angular ao Razor. O Razor abre a página, e o Angular cuida da tela. O build do Angular vai para App/wwwroot/front, com nomes fixos. Comece só com o título, Plano de Corte, abrindo direto no início. Troque a barra cinza do modelo por um topo leve, e tire os exemplos do menu.

## Pedido 4, 19/12/2026 às 14:14:52

Quero uma identidade própria, de oficina de serralheria. Fundo cinza bem claro, aço escovado em tons de grafite, e laranja de solda só para destacar. Sem degradê. Números grandes, fáceis de ler de longe. Use a fonte Inter, que já está em front/public/fontes. Na tela inicial, mostre os trabalhos, cada um com o desenho da peça em SVG: portão, grade, escada e corrimão. Em cada um, quantas barras vai usar e quanto sobra. Crie quatro trabalhos de exemplo, e aproveite a largura da tela no computador.

## Pedido 5, 19/12/2026 às 14:17:05

Ao tocar em um trabalho, abre o plano de corte em SVG. Cada barra aparece inteira, em escala, com os pedaços na ordem do corte e a medida escrita em cada um. A sobra fica hachurada. Some a espessura do disco em cada corte. Barras iguais aparecem uma vez só, com o número de vezes. Passar o mouse ou o teclado em um pedaço mostra de qual parte do portão ele é.

## Pedido 6, 19/12/2026 às 14:19:09

Agora o cálculo que aproveita melhor a barra. A conta roda no servidor, em C#, separada por perfil de aço. Compare com o corte feito na ordem da lista e mostre a economia em barras, em metros e em reais. O resultado nunca pode ser pior que o da ordem da lista.

## Pedido 7, 19/12/2026 às 14:21:51

Crie a tela para montar o trabalho, em /Trabalho. A pessoa escolhe portão, grade, escada ou corrimão, e informa largura, altura e o espaço entre as barras. O desenho muda enquanto ela digita, com as cotas, e a lista de peças sai pronta. Ela também pode incluir ou mudar uma peça à mão.

## Pedido 8, 19/12/2026 às 14:23:58

Agora as sobras. Pedaço que ainda serve vai para a prateleira de sobras, em /Sobras, desenhada em SVG, separada por perfil e com a medida de cada ponta. O próximo plano usa as sobras primeiro, antes de abrir uma barra nova. A pessoa escolhe o tamanho mínimo que vale a pena guardar.

## Pedido 9, 19/12/2026 às 14:27:04

Crie o modo oficina, em /Oficina, feito para o celular ao lado da serra. Uma barra por vez, com a próxima medida bem grande. A pessoa toca em Cortei, o pedaço muda no desenho, e aparece a medida seguinte. Deixe desfazer o último toque. No fim, mostre o que guardar na prateleira.

## Pedido 10, 19/12/2026 às 14:28:50

Faça a folha para imprimir em A4, com o desenho do trabalho, as barras, as medidas e um quadrado para marcar cada corte. No computador, o plano e a folha precisam caber sem rolar para os lados.

## Pedido 11, 19/12/2026 às 14:30:34

Grave tudo no banco do ERP, em coleções próprias, usando o DBAccess. O trabalho montado em /Trabalho passa a ser salvo, com nome e cliente, e abre direto no plano de corte. O cliente e o preço da barra vêm do cadastro do ERP, só para leitura. A mesma sobra nunca entra em dois trabalhos, mesmo com duas pessoas salvando juntas. Plano que já começou a ser cortado não muda mais. Use sempre o horário de Brasília.

## Pedido 12, 19/12/2026 às 14:37:02

Por último, crie um projeto Testes, sem banco de dados. Teste se todas as peças aparecem no plano uma única vez, se nenhuma barra passa do tamanho, a espessura do disco, peça maior que a barra, a mesma sobra em dois trabalhos, e se o plano nunca gasta mais que a ordem da lista. Compile tudo e me diga o resultado.

## Pedido 13, 19/12/2026 às 14:40:22

Vi as telas, e dá para melhorar. No plano de corte, as barras são o mais importante, então elas sobem para o topo. No computador, o desenho, a economia e os botões ficam em uma coluna ao lado. Na tela de montar, o nome da peça não pode aparecer cortado. Nos números grandes, a vírgula não pode encostar no texto de baixo. Deixe excluir um trabalho que ainda não começou a ser cortado, com confirmação, e devolva para a prateleira as sobras que ele usava. Inclua isso nos testes e rode todos de novo.
