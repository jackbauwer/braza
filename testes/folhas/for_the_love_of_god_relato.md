# Relato v2: For The Love of God (Steve Vai), vídeo SBRoI0sG8Jg — Expert mais cheio

## Resultado
| | antes | depois |
|---|---|---|
| ataques | 1266 | 1309 (+43, +3,4%) |
| notas (contando trilhas) | 1293 | 1339 (+46) |
| notas longas | 199 (em 190 ataques) | 198 (em 187 ataques) |
| intervalos abaixo de 0,10 s | 418 | 473 |
| intervalos abaixo de 0,16 s | 811 | 859 |
| menor intervalo | 0,0765 s | 0,0765 s |
| menor intervalo na mesma trilha | 0,0765 s | 0,0765 s |
| acordes de 2 trilhas | 27 | 30 |
| acordes de 3 trilhas | 0 | 0 |

- O ganho é pequeno porque a fonte não tem mais: a v1 já mostrava 1266 dos 1284 ataques escritos na 19608. Sobravam 18 notas tiradas por velocidade (c.63, 82, 103, 104, 105), 36 grupos de apojatura e 5 acordes raspados. Desses 59 candidatos entraram 43 e ficaram fora 16.
- 32 dos 43 ataques novos são apojaturas. Elas existem na fonte, mas a distância até a nota principal (0,0765 s) é convenção, não ritmo escrito. As outras versões do site escrevem várias delas com outro ritmo (ver "Do que duvido").
- Nenhuma corrida mudou. O maior grupo rápido que contém nota nova tem 3 notas.
- Sincronia: nenhuma linha de tempo mudou, nenhuma nota existente saiu do lugar nem trocou de cor, e o final livre está idêntico (conferências abaixo).
- O `0,0764` que o `confere_mapa.py` mostra como menor intervalo é arredondamento dele (4 casas); o valor é 0,07648 s antes e depois.

## O que a fonte tem (contado por script no leitor da página)
- 19608, faixa 2 "Gtr. 1 (disto.)": 1454 figuras = 1284 ataques + 99 ligaduras + 34 pausas + 37 apojaturas. 145 compassos, todos em 2/2 com soma 16, sem repetições, andamento escrito 100.
- Compasso N da folha = compasso N da fonte: número de ataques e soma das posições iguais em 137 dos 145 compassos da v1; os 8 diferentes são só os esperados (63, 82, 103, 104, 105 pelas notas tiradas; 33, 83, 119 pela segunda trilha que faltava).
- As 37 apojaturas formam 36 grupos: 34 isoladas, 1 de acorde (c.44, duas figuras) e 1 abafada (c.118). Não há raspada de várias cordas abafadas como em Die to Live.
- 30 ataques são acordes: 25 de 2 cordas e 5 de 3 cordas (os 5 com marca de raspada). Nenhum de 4 cordas ou mais.
- Nenhum trinado marcado.

## Regras, uma a uma
1. **Apojaturas: entraram 32 de 36 grupos** (30 isoladas, 1 de acorde, 1 abafada). Uma nota por grupo, a 1/2 semicolcheia (0,0765 s) antes da principal, tirando o tempo da nota, ligadura ou pausa anterior. A apojatura da primeira nota de um compasso está escrita e contada no fim do compasso anterior (c.3, 7, 11, 31, 34, 39, 63, 117).
   - Fora, a menos de 0,075 s de outra nota: c.63 antes da pos. 12,25 (a fonte tem uma semifusa 0,038 s antes) e c.82 antes da pos. 12 (nota anterior a 0,0765 s; ficaria a 0,038 s das duas).
   - Fora, mesma trilha: c.108 antes da pos. 15. Tem a mesma altura da nota anterior, que está a 0,0765 s; cairia na mesma trilha. Para incluir fora do contorno: no c.108, trocar o `2:1` da pos. 14 por `2:1/2 3:1/2` e o c.108 da conferência de 12 para 13.
   - Fora, final congelado: c.141 antes da pos. 2.
2. **Notas longas (`lig`): zero.** Das 99 figuras ligadas, todas estão na mesma casa e corda da nota de origem; nenhuma tem bend, hammer ou pull-off próprio. Uma tem marca de slide (c.37 pos. 12), mas sem mudar de altura. Os 21 bends de sobe e solta estão todos dentro de uma figura só, sem ritmo próprio. Duas ligaduras trazem texto de alavanca numa figura separada (c.65 pos. 12 e c.68 pos. 6); ficaram como uma nota, pela regra da alavanca.
3. **Acordes.** Os 30 ataques que são acorde na fonte têm 2 trilhas, conferido por posição. Três estavam em uma trilha e ganharam a segunda (marca `2t`): c.33 pos. 4 e c.119 pos. 4 (raspada de palheta em duas cordas abafadas, como a do c.74, que já tinha 2 trilhas) e c.83 pos. 1 (ver dúvidas). Terceira trilha (`3t`): nenhuma, porque o maior acorde da fonte tem 3 cordas.
4. **Rasqueios (`rasq`): entraram 7 notas, ficaram fora 7.** Cada rasqueio são 3 notas dentro de uma semicolcheia (posições 0, 3/8 e 5/8), a 0,057 e 0,038 s uma da outra: como escritas não cabem. Entrou uma nota a mais por rasqueio, no meio da semicolcheia (0,0765 s de cada vizinha), em trilha livre entre as duas vizinhas: c.103 e c.104 pos. 1,5 e 9,5; c.105 pos. 1,5, 6,5 e 9,5. Essa nota fica a cerca de 0,02 s de onde a fonte escreve.
5. **Acordes raspados (`rasp`): entraram 4, ficou fora 1.** A 19608 escreve um acorde de 3 cordas com raspada e a palavra "rake" em c.103 e c.104, pos. 6 e 14 (e no c.122 pos. 8). A 19609 escreve as mesmas três alturas como três notas separadas nas pos. 5, 5,5 e 6; a 19610 escreve uma apojatura antes da pos. 6. Entrou uma nota logo antes de cada acorde (pos. 5,5 e 13,5, trilha 1: é a nota do meio do acorde, da mesma altura da nota anterior). É o único ponto em que usei outra versão; motivo: três leituras concordam que há ataque antes do topo do acorde.
   - Fora, mesma trilha: c.122 antes da pos. 8. A nota seria mais grave que o acorde, e as trilhas 1 e 2 são do próprio acorde, a 0,0765 s.
   - Só na 19609 e fora: a nota mais grave do acorde, nas pos. 5 e 13 de c.103 e c.104 (4 notas). Não há trilha livre sem repetir a trilha 1 a 0,0765 s.
6. **Notas tiradas dos c.63 e c.82 (`vel`): nenhuma voltou.** As 4 ficariam a 0,038 s de uma nota existente (c.63 pos. 12 e 13,75; c.82 pos. 3,25 e 3,75). As do c.82 também alongariam a corrida.

## O que ficou de fora, por item (16 dos 59 candidatos da 19608)
| item | quantas | onde |
|---|---|---|
| a menos de 0,075 s de outra nota | 13 | 7 notas de rasqueio (c.103 ×2, c.104 ×2, c.105 ×3); c.63 pos. 12 e 13,75; c.82 pos. 3,25 e 3,75; apojaturas de c.63 (12,25) e c.82 (12) |
| mesma trilha de vizinha a menos de 0,115 s | 2 | apojatura do c.108 (15); nota antes do acorde raspado do c.122 (8) |
| criaria ou alongaria corrida | 0 | as 3 do c.82 também cairiam aqui, mas já estão contadas na primeira linha |
| trinados não expandidos | 0 | a 19608 não marca trinado |
| final congelado | 1 | apojatura do c.141 (2) |

Fora dessa conta, por existirem só em outra versão: as 4 notas graves dos acordes raspados (19609) e um trinado que a 19609 escreve por extenso no c.46, pos. 12 a 16 (7 notas a 0,0765 s). Nada disso entrou.

## Compassos alterados (31)
Marcas em comentário no fim de cada linha da folha: `apoj` apojatura isolada; `apoj-ac` apojatura de acorde; `rasp` raspada (nota abafada antes da principal, ou nota antes de acorde raspado); `rasq` rasqueio reposto; `2t` segunda trilha em acorde. Não há `lig`, `3t`, `vel` nem `cor`.

| compasso | ataques a mais | regra |
|---|---|---|
| 1, 5, 9, 15, 17, 21, 38, 46, 49, 60, 61, 78 | +1 cada | apoj |
| 3, 7, 11 | +1 cada | apoj da primeira nota do 4, 8 e 12 |
| 31, 34, 39, 63 | +1 cada | apoj da primeira nota do 32, 35, 40 e 64 |
| 33 | +1 | apoj (pos. 14); 2t (pos. 4) |
| 44 | +1 | apoj-ac (pos. 6) |
| 48, 106 | +2 cada | apoj |
| 131 | +4 | apoj |
| 132 | +2 | apoj (pos. 8/3 e 16/3; a pos. 14 em diante não mudou) |
| 117 | +1 | rasp da primeira nota do 118 |
| 103, 104 | +4 cada | 2 rasq (pos. 1 e 9) e 2 rasp (pos. 6 e 14) |
| 105 | +3 | rasq (pos. 1, 6 e 9) |
| 83, 119 | 0 | 2t |

Soma: 30 apoj + 1 apoj-ac + 1 rasp abafada + 4 rasp de acorde + 7 rasq = 43.
Os c.13 e c.36 eram `=3` e `=34` e estão escritos por extenso com o conteúdo antigo, porque os c.14 e c.37 não têm apojatura; nada muda neles. O c.9 (`=5`) e o c.104 (`=103`) continuam como referência.

Ataques novos por trecho de 30 s (0–30, 30–60, ...): 6, 3, 3, 7, 2, 1, 1, 0, 13, 1, 6, 0. Os 13 são os arpejos (c.103 a 106).

## Cores
- Trocadas em notas que já existiam: nenhuma (conferido por script).
- Apojatura: cor pelo contorno em relação à principal e à anterior; mesma altura da anterior = mesma trilha, sempre a 0,1275 s ou mais (c.31, 34, 38, 39, 48 ×2, 131 ×4, 132 ×2).
- Exceções de contorno, todas em nota nova:
  - c.1, 5, 9, 17, 21 (pos. 8): a apojatura é mais grave que a principal, que está na trilha 1. Ficou na trilha 2, igual nas cinco repetições do tema.
  - c.61 (pos. 4): mais aguda que a principal, que está na trilha 5. Ficou na 4.
  - c.60 (pos. 10): altura entre a anterior (trilha 3) e a principal (trilha 2), ambas a 0,0765 s. Ficou na 4.
  - c.49 (pos. 8): altura entre a anterior e a principal, que já estavam as duas na trilha 2. Ficou na 1.
  - c.3, 7, 11: mais aguda que a anterior, mas na mesma trilha 2 (não há trilha entre a 2 e a 3).
- Apojatura de acorde (c.44): trilha 2, a mesma altura do acorde anterior, sem repetir trilha do acorde alvo.
- Abafada (c.117): trilha 3, logo abaixo do alvo.
- Riffs e frases repetidas seguem com as cores de antes.

## Notas longas
- 3 deixaram de ser longas porque cederam 1/2 semicolcheia à apojatura e caíram de 0,408 s para 0,331 s: c.117 pos. 13 1/3, c.132 pos. 0 e pos. 2 2/3. Outras 5 continuam longas, um pouco mais curtas (c.4 e c.8 pos. 8, c.17 pos. 4, c.48 pos. 8, c.60 pos. 12).
- Entraram 2 longas: as segundas trilhas dos c.33 e c.119. 199 − 3 + 2 = 198.

## Conferências por script
Base: a `folha.txt` da v1 recompilada deu arquivo idêntico a `mapas\SBRoI0sG8Jg.guitarra.txt` (mesmo SHA-256, 4322149008CF...). A cópia que está em `build\musica_A\SBRoI0sG8Jg.guitarra.txt` é outra, mais antiga; não usei.

`python build/musica_A/v2/confere_v2.py` (meu, fica na pasta):
```
1) folha v1 x folha v2
   linhas titulo/compasso/tempo/toque/parte/marco/ajustes: v1 17, v2 17, identicas: True
   compassos: v1 145, v2 145
   soma de cada compasso igual a v1: True (todas 16: True)
   compassos com conteudo diferente: 31 -> 1 3 5 7 9 11 15 17 21 31 33 34 38 39 44 46 48 49 60 61 63 78 83 103 104 105 106 117 119 131 132
   compassos 133 a 145 identicos: True
2) mapa instalado x mapa v2
   linhas que nao comecam com "nota": 587 e 587, identicas byte a byte: True
   final congelado (tempo >= 322.5 s): 51 e 51 linhas nota, identicas byte a byte e na mesma ordem: True
   primeira linha congelada: nota 322.72866 0.000 4 1.0 | ultima: nota 349.64821 2.340 4 1.0
3) instantes de ataque do mapa instalado presentes no novo (0,5 ms): 1266 de 1266; faltando: 0
   iguais ate a 5a casa: 1266 de 1266
4) cores trocadas em notas que ja existiam: 0 []
   instantes antigos que ganharam trilha: 3 -> 78.923 s 1 -> 12; 200.826 s 4 -> 24; 289.385 s 1 -> 12
   notas antigas com outra duracao no mapa: 8 -> 8.565 s tr2 2.080->2.015; 18.354 s tr2 2.080->2.015; 39.768 s tr3 0.520->0.455; 116.243 s tr1 0.780->0.715; 146.222 s tr1 1.040->0.975; 285.918 s tr4 0.347->0.000; 320.587 s tr2 0.347->0.000; 320.995 s tr3 0.347->0.000
5) numeros
   instalado ataques 1266, notas 1293, longas 199 notas em 190 ataques, acordes de 2 trilhas 27, de 3 trilhas 0
             menor intervalo 0.0765 s; abaixo de 0,075: 0; abaixo de 0,10: 418; abaixo de 0,16: 811; menor na mesma trilha 0.0765 s
   v2        ataques 1309, notas 1339, longas 198 notas em 187 ataques, acordes de 2 trilhas 30, de 3 trilhas 0
             menor intervalo 0.0765 s; abaixo de 0,075: 0; abaixo de 0,10: 473; abaixo de 0,16: 859; menor na mesma trilha 0.0765 s
6) ataques novos: 43 | por trecho de 30 s: 6 3 3 7 2 1 1 0 13 1 6 0 0
   notas novas (contando trilhas): 46 (em ataque novo: 43; trilha a mais em ataque antigo: 3)
   a) nota nova a menos de 0,075 s de outra: 0 (menor distancia de uma nota nova a vizinha: 0.0765 s)
   b) nota nova na mesma trilha de vizinha a menos de 0,115 s: 0 (menor distancia na mesma trilha: 0.1275 s)
   c) corridas (6 ou mais notas, intervalos abaixo de 0,095 s): instalado 16 (340 notas), v2 16 (340 notas), identicas nota por nota: True
      ataques novos dentro ou encostados em corrida: 0
      maior grupo de notas rapidas (intervalos abaixo de 0,095 s) que contem nota nova: 3 notas
RESULTADO: tudo certo
```

`python build\ouvir\confere_mapa.py mapas\SBRoI0sG8Jg.guitarra.txt build\musica_A\v2\SBRoI0sG8Jg.guitarra.txt`:
```
linhas que nao sao nota identicas: True (587 e 587)
ataques antigos ausentes no novo: 0 []
  ataques               1266.0000 ->  1309.0000
  notas                 1293.0000 ->  1339.0000
  longas                 199.0000 ->   198.0000
  menor                    0.0764 ->     0.0764
  abaixo_010             418.0000 ->   473.0000
  abaixo_0071              0.0000 ->     0.0000
  menor_mesma_trilha       0.0765 ->     0.0765
  por_s                    3.6335 ->     3.7561
ataques novos: 43 | por trecho de 30 s: 6 3 3 7 2 1 1 0 13 1 6 0 0
```
Compilação com a conferência: 0 erros, 0 avisos, 145 compassos, fim 354,85 s, última nota em 349,65 s (vídeo: 368 s). `mapas\SBRoI0sG8Jg.trechos.txt` não foi tocado; nada fora de `build\musica_A\v2\` foi alterado.

## Releitura (conferencia.txt)
- Página da 19608 recarregada depois da folha pronta; contagem de cada compasso feita por regra escrita em código, sem usar a folha. Total 1309; o compilador não achou diferença em nenhum dos 145 compassos.
- Segunda checagem, também a partir da fonte: por compasso, soma das posições esperadas e número de acordes. 0 diferença em 145.
- Terceira: posição de cada acorde. Os 30 da fonte e os 30 ataques de 2 trilhas da folha estão nos mesmos 30 lugares.
- O que a releitura confirma: contagem, posição de cada ataque e quais ataques são acorde. O que ela NÃO confirma: as decisões que ela mesma repete (apojatura a 1/2 semicolcheia; rasqueio de 3 notas contado como 2; uma nota antes dos acordes raspados de c.103 e c.104 e nenhuma antes do c.122, que entrou no código como exceção escrita; semifusas dos c.63 e c.82 fora).
- Cores: os sinais de contorno (mais aguda, mais grave, igual) de cada apojatura contra a nota anterior e a principal saíram da fonte por script; a escolha da trilha foi minha, à mão, e não tem segunda conferência.
- Limite: todas as leituras são de máquina, pela mesma página e pelo mesmo leitor. Não houve releitura no olho.
- Capturas: só capturas de tela em escala baixa para fazer o leitor carregar; ficam na pasta de resultados da sessão, fora do projeto, e não foram usadas para ler notas. Nada da tablatura foi gravado no projeto.

## Outras versões no site (achadas pelo sitemap)
- 19609 "(2)": 130 compassos em 4/4 a 101, sem o final livre; 1189 ataques e 23 grupos de apojatura na guitarra. Mesma linhagem da 19608 (81 dos 130 compassos com ataques nas mesmas posições). Tem mais ataques que a 19608 em 11 compassos e menos em 33.
- 19610 "(3)": 144 compassos em 4/4 a 100; 1245 ataques e 48 grupos de apojatura. Mesma linhagem, mais magra em ataques.
- 19606 "(4)": 58 compassos, incompleta. 19607, 19611 e 19612 são ao vivo (G3), outra gravação; não abri.
- Fiquei com a 19608 em tudo, menos nas 4 notas antes dos acordes raspados (regra 5).

## Do que duvido
- **Posição das apojaturas do tema.** As três versões escrevem o mesmo enfeite com ritmos diferentes. Nos c.4, 8 e 12, a 19609 põe a nota de enfeite no tempo (pos. 0) e a principal uma semicolcheia depois; a 19610 põe a principal na pos. 2 (li só o c.4 dela). Nos c.1, 5 e 17 (os que li na 19610), ela escreve a nota grave uma colcheia antes (pos. 6), não colada na principal; a 19609 concorda com a 19608 (apojatura). No c.15, a 19609 e a 19610 põem a principal na pos. 8, não na 6. Se as notas novas do tema soarem fora do lugar, é por aqui. Saem pelas marcas `apoj` dos c.1, 3, 5, 7, 9, 11, 15, 17 e 21.
- c.131 e c.132 (6 apojaturas): todas têm a mesma altura da nota anterior; pode ser só um slide a partir dela, sem novo ataque. Além disso o trecho já fica a 5 s do final livre.
- c.83 pos. 1 (`2t`): na fonte é a nota da corrida mais uma corda grave abafada, no meio de uma corrida de 13 por segundo. Entrou pela regra dos acordes; para tirar, trocar `24:1/2` por `4:1/2`.
- c.103 a c.105: os 7 `rasq` estão no meio da semicolcheia, não onde a fonte escreve; as 4 `rasp` de acorde vêm da comparação entre versões. É o trecho que mais mudou (+11 em 3 compassos).
- c.49 e c.60: cor fora do contorno (acima).
- c.46: a apojatura antes da pos. 12 pode ser o começo de um trinado (a 19609 escreve trinado ali).
- c.19 pos. 0 e c.68 pos. 2 e 6: a 19609 escreve como nota nova o que a 19608 escreve como bend ou alavanca dentro de nota ligada. Ficaram como estão; são candidatos para testar de ouvido.
- c.133 a c.145: intocados.

## Não verificado
- Nada foi ouvido e o jogo não foi aberto. A sincronia só está garantida pela conferência de que tempos e notas antigas não mudaram.

## Fontes e arquivos
- https://guitarprotabs.org/tabs/vaisteve/for-the-love-of-god-19608 (faixa 2 "Gtr. 1 (disto.)", visão "Tab + notation"), lida no leitor da própria página, sem download. Comparadas do mesmo jeito: .../for-the-love-of-god-2-19609 e .../for-the-love-of-god-3-19610. robots.txt conferido: permite.
- Nesta pasta: `folha.txt`, `conferencia.txt`, `SBRoI0sG8Jg.guitarra.txt`, `relato.md` e `confere_v2.py` (o script das conferências acima).

## Depois do relato (integração, 25/12/2026)
- c.83 pos. 1: a segunda trilha (marca `2t`) foi retirada. Era um acorde no meio da corrida de 13 notas por segundo, onde o jogador já perdia mais notas. O compasso voltou a ser idêntico ao da v1. Total: 1309 ataques, 1338 notas.
- O jogo mostra no máximo 2 trilhas por ataque em qualquer dificuldade (Tab.cs, TabLevel): terceira trilha na folha não aparece na tela.

- c.131 e c.132: as 6 apojaturas foram retiradas. Têm a mesma altura da nota anterior e podem ser só o deslize até a nota seguinte, sem palhetada; nota sem som pesa mais que enfeite ausente. Os dois compassos voltaram a ser idênticos aos da v1. Total: 1303 ataques.

