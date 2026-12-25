# BRASA

Jogo de ritmo para Windows. Abra o `BRASA.exe` com dois cliques. Não precisa de instalação. A internet só é usada para tocar vídeos do YouTube.

## Controles

| Tecla | O que faz |
|---|---|
| A S J K L | tocar as cinco trilhas (segure nas notas longas) |
| Espaço | ativar o especial, com a barra pela metade ou mais |
| ← → | na partida, corrigir o atraso à mão |
| R (segurar) | recomeçar a música |
| Esc | pausar |
| F11 | alternar entre tela cheia e janela |

As notas com borda de gelo enchem o especial.

Em Opções (tecla O), "Efeitos na partida" diminui faíscas e fogo, e "Tremor da tela" desliga o tremor.

## Atraso do fone

O atraso fica fixo durante a partida e só muda quando você mexe: ← e → na partida, ou Opções (tecla O).

Quando o atraso muda mais de 30 ms e há músicas já alinhadas, o jogo pergunta: "Você trocou de fone?".

- **S, sim:** as músicas passam a usar o atraso novo.
- **N, não:** foi só a medida que mudou. As notas ficam no mesmo lugar em relação ao som.
- **Esc:** decide depois. A pergunta volta quando o jogo abrir.

O jogo guarda uma cópia antes. Em Opções, Z desfaz a resposta. Enter em cima do atraso não muda mais o valor; só ← e → mudam.

O ajuste automático vem desligado. Se você ligar em Opções, ele corrige no máximo 30 ms e não salva nada.

## Músicas que seguem a guitarra

O mapa segue as notas da guitarra, a partir de uma transcrição feita por fãs. Prontas: "Impulse", "For The Love of God", "Tender Surrender", "The Animal", "Die to Live", "Pride and Joy" e "Cliffs of Dover".

### Mapas completados em 25/12/2026

Quatro mapas ganharam notas que a transcrição tinha e a primeira leitura deixou de fora. Em três deles são quase só apojaturas e raspadas a cerca de 0,08 s da nota principal; em "The Animal" a maior parte são corridas rápidas repostas. Nenhuma nota antiga mudou de instante, e os finais livres já acertados de ouvido ficaram idênticos.

No Expert, o jogo esconde uma nota que fique a menos de 0,07 s de outra. Por isso as corridas mais rápidas continuam simplificadas:

- "Tender Surrender" recebeu de volta, nota por nota, os três grupos de 13 notas por tempo (em 3:13, 3:15 e 3:21; 21 notas, a 0,071 s uma da outra). Outras 50 notas da transcrição ficam a 0,066 s ou menos e não cabem.
- "For The Love of God" já tem as corridas inteiras, a 13 notas por segundo. Faltam só 11 notas de rasqueio e floreio, a 0,04 a 0,06 s.

| Música | Ataques antes | Depois |
|---|---|---|
| Die to Live | 676 | 716 |
| The Animal | 718 | 829 |
| For The Love of God | 1266 | 1303 |
| Tender Surrender | 951 | 979 |

- "Impulse" ficou como estava: a transcrição disponível tem só 2 apojaturas na música inteira, e o mapa já junta as guitarras.
- O jogo mostra no máximo 2 trilhas por acorde, em qualquer dificuldade.
- "Tender Surrender": as 3 últimas notas nunca chegam. O alinhamento do final as põe em 308 a 310 s e o vídeo acaba em 305 s. Já era assim antes; o alinhamento do final é o feito de ouvido e não foi mexido.
- Mapas anteriores: `versoes\mapas_20261225_023149` (as duas primeiras), `versoes\mapas_20261225_115702` (as duas últimas) e `versoes\mapas_20261225_171720` ("Tender Surrender" antes das corridas, com 958 ataques). Para voltar, copie o arquivo de lá para `mapas` com o jogo fechado.

### Alinhamento medido

"Pride and Joy" e "Cliffs of Dover" ganharam, na madrugada de 25/12/2026, um alinhamento tirado do som do próprio vídeo. Na manhã do mesmo dia as duas foram realinhadas de ouvido em "Alinhar música".

- "Pride and Joy" voltou ao alinhamento medido às 11:06. "Desfazer o último ajuste" volta ao de ouvido.
- "Cliffs of Dover" segue com o de ouvido. "Desfazer o último ajuste" volta ao medido.
- Tudo o que já valeu fica guardado em `dados\youtube\anteriores`.

A medida acerta o ajuste fino, mas sozinha não sabe em que tempo do compasso a nota cai. Em "Pride and Joy" ela e o ouvido concordam (40 ms de diferença no corpo da música). Em "Cliffs of Dover", de 2:20 em diante, discordam em até meio segundo, e ainda não foi decidido quem está certo.

- "Cliffs of Dover" começa sem notas: os primeiros 26 segundos são a introdução livre, e os tempos dela na transcrição eram estimados.
- "Pride and Joy" perdeu a primeira nota: o vídeo começa já na segunda.
- Os mapas antigos estão em `versoes\mapas_20261225_023149`.

### Alinhar música: uma vez por vídeo

Abre sozinho na primeira vez. Depois, fica no menu do vídeo, em "Alinhar música". Leva o tempo da música mais uns 3 minutos, com o mesmo fone que você usa para jogar.

1. **Achar o lugar.** O vídeo toca uns 20 segundos. Bata qualquer tecla em cada nota da guitarra que ouvir. O jogo reconhece o ritmo e acha o ponto. Se ficar em dúvida, mostra opções nas teclas 1 a 3; se não reconhecer, pede de novo.
2. **Ajuste fino.** O trecho repete com as notas na pista. ← → movem 10 ms, com Shift 50 ms, com Ctrl 1 ms. PageUp e PageDown movem uma batida. Também dá para arrastar a pista com o mouse. Enter quando estiver certo.
3. **A música toda.** Bata junto do começo ao fim, de ouvido: Espaço na batida, ou A S J K L nas notas da guitarra. As notas não aparecem de propósito, para você seguir o som e não a tela. No fim, uma linha mostra cada trecho em verde, amarelo ou vermelho. Nos vermelhos, Enter ajusta vendo as notas e T toca de novo só aquele trecho. A tecla 2 faz uma segunda passada, que deixa o resultado mais preciso.
4. **Conferir.** O jogo toca 5 trechos com as notas. Enter se estiver certo, ← ou → para ajustar.

Pode sair no meio: na volta, escolha "Continuar de onde parei". Quem tem pressa pode usar "Conferir em 6 pontos", que é menos preciso.

O resultado fica salvo e travado, e a partida começa direto. O alinhamento anterior é guardado em `dados\youtube\anteriores`, e "Desfazer o último ajuste" volta a ele. Antes de desfazer, o jogo diz o que vai mudar e pede confirmação. Apertar de novo não refaz.

Se um ponto não combinar com os vizinhos, o jogo pergunta em que nota a mudança começa. O que vem antes não se mexe. Backspace diz que foi engano, e G diz que a música vai mudando aos poucos.

### Final livre, nota por nota

"Tender Surrender" e "For The Love of God" terminam sem batida constante. Primeiro alinhe a música, depois acerte o final em "Alinhar música", "Acertar o final livre, nota por nota".

1. Escolha a velocidade com V: normal, três quartos ou metade.
2. Cada pedaço de uns 10 segundos toca duas vezes. Bata uma tecla por nota da guitarra. Aperte F quando a guitarra acabar.
3. Se o jogo não tiver certeza, ele oferece tocar de novo a parte mais fraca.
4. Confira cada pedaço vendo as notas. ← → movem todas; ↑ ↓ escolhem uma nota só. Enter quando estiver certo. No fim, fica salvo.

Pode sair no meio e continuar depois. Os toques ficam guardados em `dados\youtube\toques`.

### Propostas de correção

Ao abrir uma música, o jogo pode propor corrigir um trecho. Enter aceita, N recusa e Esc deixa para depois. Nada muda sem você aceitar.

### Durante a partida

| Tecla | O que faz |
|---|---|
| ↑ ↓ | adiantar ou atrasar a música inteira em 10 ms, com Shift 50 ms |
| ← → | o mesmo, em 1 ms |
| PageUp, PageDown | mover a música inteira uma batida |
| Backspace | desfazer o que você mudou nesta partida |

As mudanças ficam salvas.

O ajuste automático das Opções não mexe nessas músicas.

### O que o jogo aprendeu

No resultado da partida, a tecla C abre esta tela. Durante a partida o jogo só observa.

- **Treinar:** os trechos em que você mais perde notas. Enter toca o trecho em laço, a três quartos da velocidade. V troca a velocidade.
- **Sugestões:** no máximo três, com o motivo e em quantas partidas apareceu. Para avaliar as notas, o jogo precisa de 4 partidas em Expert. Enter mostra o trecho com e sem a mudança (Espaço compara), e só então você aceita com Enter ou recusa com N.
- **Mudanças feitas:** Z desfaz. Se uma mudança não ajudar nas partidas seguintes, o jogo oferece voltar atrás.

Uma nota perdida muitas vezes não vira sugestão: pode ser só difícil. O jogo só sugere quando você aperta sempre a mesma outra tecla, ou sempre no mesmo outro tempo.

Quem decide é o seu ouvido. O mapa original nunca é alterado, e cada versão do mapa tem o seu recorde.

## Registro das partidas

Cada partida deixa um arquivo em `dados\partidas` com o erro de cada acerto, as notas perdidas e o atraso usado. Serve para descobrir o que aconteceu se algo sair do tempo. Pode apagar.

## Outros vídeos do YouTube

No menu, aperte V para colar um link. O vídeo toca ao lado da pista. Depois escolha:

- **Fazer um mapa rápido**: você bate o tempo e o jogo distribui as notas nele. As cores não seguem a guitarra.
- **Criar mapa tocando**: você toca A S J K L junto com a música e o jogo grava.
- **Escolher o arquivo de música**: se você tiver a música em arquivo na pasta `musicas`, o mapa sai dela, com as cores seguindo a melodia. O som continua sendo o do vídeo. Na primeira vez, bata Espaço nas notas que ouvir e aperte Enter.

Alguns vídeos não podem ser tocados fora do YouTube. Nesse caso o jogo avisa.

## Músicas em arquivo

1. No menu, aperte F para abrir a pasta `musicas`.
2. Copie os arquivos para lá (mp3, m4a, flac, wav ou wma).
3. Volte ao jogo e aperte F5.

O mapa é criado na hora, nas quatro dificuldades.

## Pastas

- `musicas`: suas músicas
- `mapas`: mapas que seguem a guitarra
- `dados`: recordes, configurações e os mapas que você criou
- `versoes`: versões anteriores do jogo
- `src`: código-fonte em C#
- `build.ps1`: recompila o jogo
- `testes` e `build`: material dos testes, pode apagar
