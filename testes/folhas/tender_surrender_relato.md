# Tender Surrender (rYtJZAn7by4) — v3: corridas nota por nota, só o que cabe no jogo de hoje

Base: `build\musica_B\v2\folha.txt` e `conferencia.txt` como estavam em 25/12/2026 (compilam no mapa instalado, SHA-256 `0487E0DA…D805`). A pasta v2, `mapas\`, `dados\` e os arquivos de trechos não foram tocados. O jogo não foi aberto.

Fonte: só a 19650 de guitarprotabs.org, lida no leitor da própria página (objeto da partitura já carregado pela página), em aba minha, sem download, login nem captcha; a página não mostrou aviso contra acesso automático. As posições vêm da duração e da quiáltera de cada figura (frações exatas), não dos "ticks" arredondados do leitor. Nenhuma casa, corda ou nome de nota foi gravado no projeto.

Regra desta entrega: nos c.35, 37, 43, 44, 45, 47, 48, 53, 54, 55 e 60 entra toda nota da fonte que, no instante escrito, fica a 0,0705 s ou mais dos dois vizinhos no mapa final. O limite do jogo não muda (decisão do dono); a segunda entrega, `v3_inteira`, foi cancelada (ver o fim).

## Números

| | ataques | notas | longas | menor intervalo | o Expert de hoje mostra |
|---|---|---|---|---|---|
| instalado (= v2) | 958 | 1157 | 231 | 0,0770 s | 958 |
| **v3** | **979** (+21) | 1178 | 231 | 0,0711 s | 979 |

A última coluna é a regra `TabLevel` de `src\Tab.cs` refeita em Python (corte de 0,07 s sobre o tempo da partitura), não o jogo rodando.

## O que entrou

Só os grupos de 13 notas por tempo cabem (4/13 de semicolcheia = 0,07106 s). São três; cada um tinha 6 notas e passou a 13 (+7 cada):

- c.53 pos. 8 a 12 (o compasso fica igual à fonte: 37 de 37);
- c.54 pos. 0 a 4;
- c.55 pos. 12 a 16.

Só essas três linhas da folha mudaram (marcadas com `corr`); os c.35, 37, 43, 44, 45, 47, 48 e 60 ficaram idênticos aos da v2. Na conferência mudaram só as contagens dos c.53, 54 e 55.

Não existem "notas a 3/7 de semicolcheia (0,099 s)" no c.55: as pos. 0 a 12 são grupos de 7 por tempo, com notas a 2/7 (0,0660 s), e nenhuma das 21 que faltam cabe.

## Tabela por compasso

Ataques na fonte, hoje e na v3; e, das notas que não couberam, em que faixa cai a distância que teriam até a vizinha mais próxima no mapa da v3.

| comp. | fonte | hoje | v3 | não couberam | < 0,045 s | 0,045 a 0,06 | 0,06 a 0,0705 |
|---|---|---|---|---|---|---|---|
| 35 | 10 | 9 | 9 | 1 | 0 | 1 | 0 |
| 37 | 28 | 27 | 27 | 1 | 1 | 0 | 0 |
| 43 | 20 | 15 | 15 | 5 | 0 | 5 | 0 |
| 44 | 21 | 15 | 15 | 6 | 6 | 0 | 0 |
| 45 | 12 | 11 | 11 | 1 | 0 | 1 | 0 |
| 47 | 26 | 22 | 22 | 4 | 0 | 4 | 0 |
| 48 | 20 | 18 | 18 | 2 | 0 | 2 | 0 |
| 53 | 37 | 30 | 37 | 0 | 0 | 0 | 0 |
| 54 | 49 | 37 | 44 | 5 | 0 | 5 | 0 |
| 55 | 51 | 23 | 30 | 21 | 0 | 0 | 21 |
| 60 | 30 | 26 | 26 | 4 | 0 | 0 | 4 |
| soma | 304 | 233 | 254 | 50 | 7 | 18 | 25 |

## O que não coube e por quê (50 notas)

Distância que a nota teria até a vizinha mais próxima no mapa da v3, no instante escrito:

- c.35: 1 nota (pos. 12 3/4), a 0,0577 s.
- c.37: 1 nota (pos. 9 1/6), a 0,0385 s.
- c.43: 5 notas (pos. 4 1/4, 4 3/4, 6 1/4, 6 3/4, 7 3/4), a 0,0577 s.
- c.44: 6 notas: três a 0,0385 s (pos. 23/6, 31/6, 13/2) e três a 0,0192 s (pos. 11/12, 9/4, 91/12). Estas três ficam coladas nas notas que a primeira folha adiantou 1/12 de semicolcheia (pos. 1, 7/3 e 23/3, escritas na fonte em 13/12, 29/12 e 31/4); como nota existente não muda de instante, elas continuam adiantadas, e mesmo no lugar escrito as vizinhas ficariam a 0,0385 s. A fonte tem ainda 2 apojaturas sem instante escrito: ficam fora (o espaço antes da nota principal já está ocupado).
- c.45: 1 nota (pos. 5 3/4), a 0,0577 s.
- c.47: 4 notas (pos. 7 1/4, 7 3/4, 12 1/4, 12 3/4), a 0,0577 s.
- c.48: 2 notas (pos. 11 1/4, 11 3/4), a 0,0577 s.
- c.54: 5 notas do último tempo (pos. 14 1/4, 14 1/2, 15, 15 1/2, 15 3/4), a 0,0577 s.
- c.55: 21 notas dos grupos de 7 (pos. 0 a 12), a 0,0660 s.
- c.60: 4 notas do grupo de 7 (pos. 4 a 6), a 0,0660 s.

Para referência: com o limite em 0,065 s caberiam as 25 dos grupos de 7; com 0,057 s, também as 18 fusas.

## Cor trocada (1)

- c.55 pos. 192/13 (14,77): trilha 4 → 3, dentro do grupo reposto. A nota nova anterior cai entre a 5 e a 4 e não tinha trilha livre no contorno; com a troca a descida fica 5 4 3 2 1.

A troca é escolha minha, não obrigação: a regra de não repetir trilha também se cumpre sem troca nenhuma, com o grupo escrito `4:4/13 3:4/13 1:4/13 2:4/13 3:4/13 4:4/13 3:4/13 5:4/13 3:4/13 4:4/13 3:4/13 1:4/13 2:4/13`, ao preço de mais uma inversão de contorno. Essa variante não está aplicada.

Fora desse grupo nenhuma cor mudou; nenhuma nota existente mudou de instante nem de duração.

## Regras de trilha

- Nenhuma nota nova repete a trilha de um ataque vizinho a menos de 0,115 s. Nos três grupos a mesma trilha volta, no mínimo, a cada 8/13 de semicolcheia (0,142 s).
- No máximo 2 trilhas por ataque; nenhum ataque de 3 trilhas.
- Contorno: comparei na página, para todos os pares seguidos a menos de 0,2 s nos 11 compassos, o sentido da altura (nota mais aguda da figura) com o sentido da trilha. Nas notas novas ou trocadas sobram 2 inversões, as duas sem saída com 5 trilhas:
  - c.55 pos. 13,54 → 13,85: a altura sobe e a trilha vai de 4 para 3 (são seis alturas seguidas subindo e só há cinco trilhas);
  - c.55 última nota → primeira do c.56: a altura sobe e a trilha vai de 2 para 1 (o c.56 começa na trilha 1 e está fora da lista).
- Trinados dos c.6 e c.53 (pos. 4 a 8) intocados.

## Saída dos conferidores

`python build\ouvir\confere_v2.py mapas\rYtJZAn7by4.guitarra.txt build\musica_B\v3\rYtJZAn7by4.guitarra.txt --livre 254.9 --perto 0.0705 --corrida 0`

```
1) linhas que nao sao "nota"
   identicas: True (623 e 623)
2) ataques antigos no novo
   antigos 958, ausentes 0 []
3) cores e duracoes de notas que ja existiam
   cor trocada: 1 ['201.10 3>2']
   trilha a mais em ataque existente: 0 []
   notas existentes com duracao diferente: 0
4) ataques novos: 21 (de 958 para 979)
   a menos de 0.070 s de outra: 0 []
   mesma trilha a menos de 0.115 s: 0 []
   novos a ate 0,09 s da nota seguinte (apojatura): 21; os outros: 0
   distancia ate a nota seguinte: menor 0.071, mediana 0.071, maior 0.071
5) corridas (6 notas ou mais com intervalos abaixo de 0.000 s) que contem nota nova
   0 []
6) final livre congelado (nota com tempo >= 254.9)
   identicas e na mesma ordem: True (38 e 38 linhas)
7) numeros
   ataques    958.0000 ->   979.0000
   notas     1157.0000 ->  1178.0000
   longas     231.0000 ->   231.0000
   tres         0.0000 ->     0.0000
   menor        0.0770 ->     0.0710
   ab10       240.0000 ->   279.0000
   ab16       450.0000 ->   474.0000
   mesma        0.0770 ->     0.0770
   ataques novos por trecho de 30 s: 0 0 0 0 0 0 21 0 0 0
RESULTADO: PASSOU
```

(As trilhas desse conferidor contam de 0: `3>2` é a troca 4 → 3 do c.55.)

Essa saída é de quando `mapas\` ainda tinha o mapa da v2. Depois da minha primeira entrega o arquivo de `mapas\` passou a ser idêntico byte a byte ao mapa da v3 (não fui eu que copiei; não escrevi em `mapas\`). Para repetir a comparação antes/depois, use como antigo o mapa da v2, que é o mesmo arquivo de antes: `python build\ouvir\confere_v2.py build\musica_B\v2\rYtJZAn7by4.guitarra.txt build\musica_B\v3\rYtJZAn7by4.guitarra.txt --livre 254.9 --perto 0.0705 --corrida 0` dá a mesma saída, linha por linha (rodei). `confere_v3.py` também usa o mapa da v2 como base e diz a qual versão o arquivo de `mapas\` é igual.

`python build\musica_B\v3\confere_v3.py` (meu; só lê arquivos; resultado "tudo certo") confere na v3: linhas de cabeçalho da folha idênticas às da v2 com comentário (21 e 21); 78 compassos com a mesma soma; só os c.53, 54 e 55 diferentes da v2; linhas que não são `nota` idênticas byte a byte às do instalado (623); final livre idêntico (38 linhas); os 958 ataques do instalado presentes; menor intervalo 0,07105 s; instantes da folha iguais aos do mapa; nenhum ataque de 3 trilhas; a tabela acima; e a regra do jogo refeita. Trechos da saída:

```
   v3        ataques no arquivo 979; mostrados nos niveis 0 a 3: 281 449 598 979
   v3 nivel 0: deixam de aparecer 0 []; passam a aparecer 0
   v3 nivel 1: deixam de aparecer 0 []; passam a aparecer 0
   v3 nivel 2: deixam de aparecer 0 []; passam a aparecer 0
   v3 nivel 3: deixam de aparecer 0 []; passam a aparecer 21
   v3 no Expert: notas longas que mudam de comprimento no jogo: 0 []
   pares seguidos na mesma trilha a menos de 0.115 s: 5; ja estavam no instalado, iguais: 5; outros: nenhum
      os que ja estavam: c.47 pos. 11.33 (0.0770 s); c.51 pos. 10.22 (0.1026 s); c.51 pos. 11.56 (0.1026 s); c.54 pos. 9.82 (0.0840 s); c.54 pos. 13.67 (0.0770 s)
F) TABELA DA v3: ataques por compasso e, das notas que nao couberam, a faixa do intervalo que teriam
   comp | fonte | hoje | v3 | fora | <0,045 | 0,045-0,06 | 0,06-0,0705
     35 |    10 |    9 |  9 |    1 |      0 |          1 |           0
     37 |    28 |   27 | 27 |    1 |      1 |          0 |           0
     43 |    20 |   15 | 15 |    5 |      0 |          5 |           0
     44 |    21 |   15 | 15 |    6 |      6 |          0 |           0
     45 |    12 |   11 | 11 |    1 |      0 |          1 |           0
     47 |    26 |   22 | 22 |    4 |      0 |          4 |           0
     48 |    20 |   18 | 18 |    2 |      0 |          2 |           0
     53 |    37 |   30 | 37 |    0 |      0 |          0 |           0
     54 |    49 |   37 | 44 |    5 |      0 |          5 |           0
     55 |    51 |   23 | 30 |   21 |      0 |          0 |          21
     60 |    30 |   26 | 26 |    4 |      0 |          0 |           4
   soma |   304 |  233 | 254 |   50 |      7 |         18 |          25
```

## O que conferi e o que não

Por script, sobre os arquivos: tudo o que está na seção anterior; e a folha e a conferência da v3 recompilam exatamente no mapa entregue.

Na página da fonte, com as linhas finais da folha: nos 11 compassos a v3 tem 254 ataques, todos em posição da fonte menos os três adiantados do c.44, e faltam os 50 listados; e o contorno, como descrito acima. Essa conferência usa as alturas, que não gravei: não dá para repetir sem reabrir a página.

Não conferi: o jogo rodando (não abri); o som do vídeo (se o guitarrista toca mesmo 13 notas iguais por tempo ou se isso é só o jeito de a transcrição escrever uma corrida livre); os compassos fora da lista, que não reli nesta etapa.

## Dúvidas

1. Folga de 1 ms. As notas novas ficam a 0,07105 s e o jogo corta abaixo de 0,07 s. Pela leitura de `TabLevel` o corte é no tempo da partitura (antes do alinhamento com o vídeo) e o mapa grava 5 casas, então aparecem todas; `Chart.Finish` (src\Chart.cs) não esconde nota, só encurta nota longa que invade a seguinte da mesma trilha (nenhuma muda na v3). Mas isso é leitura de código e conta refeita, não o jogo.
2. Jogabilidade. A v3 cria três rajadas de 13 notas a 14 por segundo, alternando uma trilha fixa com as outras. É o que ele pediu, mas foi numa corrida de 13 por segundo que ele perdeu metade das notas em outra música. Só ele jogando decide.
3. A troca de cor do c.55 é escolha minha entre contorno limpo e cor intocada; a variante sem troca está acima.
4. No grupo de 13 do c.55, a 6ª figura tem duas notas simultâneas na fonte (uma delas chega por ligado, sem palhetada). Mantive uma trilha só, como já estava.
5. Dos 5 pares de mesma trilha a menos de 0,115 s que o mapa instalado já tem, o do c.54 pos. 13,67 → 14 é de alturas diferentes. Está fora do grupo reposto e não mexi.
6. O ganho é pequeno (21 notas em 958): das 71 que faltavam nesses compassos, 50 ficam abaixo do limite do jogo.

## Sobre a pasta `v3_inteira` (entrega cancelada)

A segunda entrega (todas as notas da fonte nos instantes escritos, 1029 ataques, menor intervalo 0,0385 s) foi cancelada pelo dono antes da conferência final do coordenador. Os três arquivos que eu já tinha gerado ficaram em `build\musica_B\v3_inteira\` e não são para instalar: com o limite de hoje o Expert esconderia 51 dos 1029 ataques, 12 deles notas que aparecem hoje. Lá, 12 notas existentes trocam de trilha e três notas do c.44 voltam ao instante escrito; o conferidor do coordenador acusa FALHOU por essas três, como esperado. `confere_v3.py` usa a folha dessa pasta como lista das posições da fonte (só tempo e trilha): se a pasta for apagada, o script deixa de rodar.
