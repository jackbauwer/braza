# BRASA

Jogo de ritmo para Windows. As notas descem por cinco trilhas e você as toca no teclado, enquanto o vídeo da música toca ao lado da pista.

- **Mapas que seguem a guitarra.** Sete músicas vêm com mapas feitos a partir de transcrições, nota por nota.
- **Suas músicas.** Ponha um arquivo (mp3, m4a, flac, wav ou wma) na pasta `musicas` e o mapa é criado na hora, em quatro dificuldades: Fácil, Médio, Difícil e Expert.
- **Qualquer vídeo do YouTube.** Cole o link e crie o mapa batendo o tempo ou tocando junto.
- **Sincronia pelo ouvido.** Um assistente alinha cada vídeo com o mapa a partir das suas batidas, e o jogo compensa o atraso do fone.
- **Treino.** Depois da partida, o jogo mostra os trechos em que você mais perde notas e deixa repeti-los mais devagar.
- **Leve.** Um executável de 0,4 MB, sem instalação. A internet só é usada para tocar os vídeos.

## Como jogar

1. Baixe o repositório inteiro (botão **Code**, **Download ZIP**) e extraia numa pasta.
2. Abra o `BRASA.exe` com dois cliques.

O `BRASA.exe` precisa das pastas `mapas` e `dados` ao lado dele: é nelas que estão as sete músicas prontas.

| Tecla | O que faz |
|---|---|
| A S J K L | tocar as cinco trilhas (segure nas notas longas) |
| Espaço | ativar o especial, com a barra pela metade ou mais |
| ← → | na partida, corrigir o atraso à mão |
| R (segurar) | recomeçar a música |
| Esc | pausar |
| F11 | alternar entre tela cheia e janela |
| V | no menu, colar um link do YouTube |
| F | no menu, abrir a pasta `musicas` |
| O | no menu, abrir as Opções |

Se as notas chegarem antes ou depois do som, acerte o atraso do fone em Opções ou com ← e → durante a partida.

O manual completo está em [LEIA-ME.md](LEIA-ME.md).

## Músicas prontas

| Música | Artista |
|---|---|
| Impulse | An Endless Sporadic |
| For The Love of God | Steve Vai |
| Tender Surrender | Steve Vai |
| The Animal | Steve Vai |
| Die to Live | Steve Vai |
| Pride and Joy | Stevie Ray Vaughan & Double Trouble |
| Cliffs of Dover | Eric Johnson |

As músicas não vêm no jogo. O som é o do vídeo, tocado pelo player oficial do YouTube. O repositório traz só os mapas e o alinhamento de cada vídeo.

## Requisitos

- Windows de 64 bits. O jogo foi feito e testado no Windows 11.
- .NET Framework 4 e WebView2, que já vêm no Windows 11.

O executável não é assinado, então o Windows pode pedir confirmação na primeira vez que você abrir.

## Compilar

O código está em `src`, em C#. Para recompilar, é preciso ter as Ferramentas de Build do Visual Studio:

```powershell
.\build.ps1 -Out BRASA_novo.exe
```

Sem `-Out`, o script substitui o `BRASA.exe`.

## Pastas

- `src`: código-fonte
- `mapas`: mapas que seguem a guitarra
- `dados\youtube`: lista das músicas prontas e o alinhamento de cada vídeo
- `testes`: testes e o gerador de mapas
- `build.ps1`: recompila o jogo
