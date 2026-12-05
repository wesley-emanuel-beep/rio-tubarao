# Rio Tubarão

Jogo educativo em pixel art sobre o lixo no Rio Tubarão (SC). Reme pela canoa, recolha o lixo, separe cada item na lixeira certa e solte os peixes presos em redes abandonadas.

**Jogue no navegador:** https://wesley-emanuel.itch.io/rio-tubarao

Projeto da Atividade Extensionista do curso de Jogos Digitais da Uninter.
ODS 14 (vida na água) · ODS 12 (consumo responsável) · ODS 4 (educação de qualidade).

## Como jogar

| Ação | Teclado e mouse | Celular |
|---|---|---|
| Remar | WASD ou setas | Arrastar o dedo na metade esquerda da tela |
| Recolher lixo | Encostar a canoa | Encostar a canoa |
| Separar | 1, 2, 3 ou clique na lixeira | Tocar na lixeira |
| Soltar peixe preso | Segurar ESPAÇO perto dele | Segurar o botão de ação |
| Pausar | ESC | Botão de pausa |

Três fases: **Margem** (aprender a separar), **Centro** (lixo dos bueiros) e **Chuva** (ondas de lixo e pneu para a logística reversa). O modo sem pressão, nas Opções, desliga o cronômetro.

## Abrir o projeto

- Unity **6000.6.12f1** (URP 2D, Input System).
- Cena: `Assets/Scenes/RioTubarao.unity`.
- Build: Web (WebGL), 960 × 540, compressão Gzip.

## Estrutura

```
Assets/
  Art/        sprites, fontes e interface
  Audio/      músicas e efeitos
  Data/       itens (lixeira, frase educativa) e fases (tempo, metas, ritmo do lixo)
  Prefabs/    lixo, peixe preso, efeitos
  Scenes/     RioTubarao.unity
  Scripts/
    Core/     texto em pixels, botões, entrada, áudio, efeitos de tela
    Game/     fluxo do jogo, canoa, lixo, separação, saúde do rio, HUD
    Data/     ItemData e PhaseData
  Editor/     import da arte e build WebGL
```

O balanceamento (tempo das fases, metas, quantidade de lixo) fica nos assets de `Assets/Data/Phases`, editáveis no Inspector.
