# 🌾 FarmClear

> Limpe sua fazenda do Stardew Valley em segundos: escolha um raio, marque o que quer remover e pronto. Tudo por uma interface dentro do jogo.
>
> *English: a SMAPI mod that clears debris, trees, stones, weeds and grass from your farm by area, using an in-game UI. See [English summary](#english-summary).*

![Versão](https://img.shields.io/badge/vers%C3%A3o-1.2.0-green) ![SMAPI](https://img.shields.io/badge/SMAPI-4.5.2%2B-blue) ![Licença](https://img.shields.io/badge/licen%C3%A7a-MIT-lightgrey)

> ## ⚠️ Aviso importante: apenas um mod, nada pirateado
> O **FarmClear é somente um mod (modificação) gratuito** feito por fã. Ele **não contém, não distribui e não oferece nenhum recurso pirateado**: nenhum arquivo, imagem, som ou código do jogo original.
> Ele **só funciona no Stardew Valley original e legítimo**, comprado em lojas oficiais (Steam, GOG, Xbox), com o SMAPI instalado. **Não** ajudamos a obter o jogo de forma ilegal e **não** apoiamos pirataria. Se você gosta do jogo, compre-o e apoie quem o criou. 💚
>
> Projeto de fã, **sem vínculo com a ConcernedApe**. *Stardew Valley* é marca e propriedade de seu criador.

## 💚 Sobre o Stardew Valley e créditos
**Stardew Valley** foi criado, desenvolvido, escrito, composto e ilustrado por **Eric Barone (ConcernedApe)**, praticamente sozinho, ao longo de anos. O resultado é um dos jogos mais acolhedores e bem feitos que existem: uma fazenda cheia de vida, personagens carismáticos, trilha sonora marcante e um mundo que dá vontade de voltar todos os dias. Esse mod só existe porque o jogo é tão bom que a gente quer ter a fazenda perfeita. Obrigado, Eric! 🌻

- 🌐 Site oficial do jogo: https://www.stardewvalley.net
- 🔧 Obrigado também ao **Pathoschild** e à comunidade pelo **[SMAPI](https://smapi.io)**, que torna os mods possíveis.

---

## 📋 Índice
1. [O que ele faz](#-o-que-ele-faz)
2. [O que você precisa](#-o-que-você-precisa)
3. [Como instalar (passo a passo)](#-como-instalar-passo-a-passo)
4. [Como usar](#-como-usar)
5. [O que é removido e o que é protegido](#-o-que-é-removido-e-o-que-é-protegido)
6. [Configuração](#-configuração)
7. [Comandos de console](#-comandos-de-console)
8. [Problemas comuns](#-problemas-comuns)
9. [Como compilar (para desenvolvedores)](#-como-compilar-para-desenvolvedores)
10. [Histórico de versões](#-histórico-de-versões)
11. [Licença](#-licença)

---

## ✨ O que ele faz
Painel dentro do jogo (tecla **F8**, botões **A-** e **A+** mudam o tamanho) com abas:

- **Fazenda**: remove árvores, pedras, ervas, galhos e grama de um raio ao redor do personagem; ara a terra livre (e dá argila); faz as plantações crescerem, colhe (inclui frutas das árvores frutíferas) e rega. Botão **Analisar** mostra o que existe antes de apagar.
- **Área**: controle fino do tamanho e da posição da área.
- **Repor**: recoloca pedras, grama, árvores, ervas e galhos em tiles livres.
- **Tempo**: parar o relógio, mudar hora e data.
- **Jogador**: energia infinita, invencibilidade, velocidade (1 a 10) e dinheiro.
- **Pesca**: captura instantânea e escolha do peixe.
- **Teleporte**.

**Drops completos:** o mod remove direto, sem ferramenta, e entrega no inventário tudo o que o jogo daria: árvore adulta = madeira (tronco + toco), seiva, a semente do tipo (bolota, semente de bordo, pinha, coco...), madeira de lei no mogno e musgo; tapper preso na árvore volta com o produto dentro; pedra = pedra + bônus (carvão, cobre, ferro, geodo), nós de minério e gema dão o minério ou a gema; ervas dão fibra e sementes mistas. Com "coletar drops" desligado, os itens caem no chão. Tocos e troncos grandes (junto com "Árvores") e pedregulhos e meteoritos (junto com "Pedras") também são removidos, com os drops do jogo.

**Chance dos drops sorteados** (semente da árvore, sementes mistas de erva, bônus de pedra, argila): o botão **Drops** da aba Fazenda alterna entre *chance do jogo*, *chance x multiplicador* (padrão x2, nunca passa de 100%) e *sempre dropa*. Também dá para fixar no `config.json` com `DropMode` (0, 1 ou 2) e `DropBoostMultiplier`.

## 🧰 O que você precisa

| Requisito | Detalhe |
|---|---|
| **Stardew Valley** | Versão 1.6 ou superior (testado na 1.6.15), **original**, no **PC** (Steam, GOG, Xbox PC) |
| **SMAPI** | Versão 4.5.2 ou superior, [download em smapi.io](https://smapi.io) |
| Ferramentas | Não precisa: o mod remove direto |

> ⚠️ **Não funciona em celular/console** (Android, iOS, Switch, PlayStation) por depender do SMAPI no PC.

## 📥 Como instalar (passo a passo)

### Passo 1: Instale o SMAPI (se ainda não tem)
1. Acesse **https://smapi.io** e clique em **Download**.
2. Extraia o arquivo baixado.
3. Execute `install on Windows.bat` (ou o instalador do seu sistema) e siga as instruções na tela.
4. Depois de instalado, abra o jogo pelo mesmo atalho de sempre (na Steam, o SMAPI é iniciado junto, conforme o guia em smapi.io). Uma janela preta de console deve aparecer junto com o jogo: isso significa que o SMAPI está funcionando.

### Passo 2: Baixe o FarmClear
1. Vá para a página de **[Releases](../../releases)** deste repositório.
2. Baixe o arquivo **`FarmClear-1.2.0.zip`** da versão mais recente.

> Se não houver nenhum arquivo `.zip` nas Releases, o mod ainda não foi publicado em formato pronto. Nesse caso veja [Como compilar](#-como-compilar-para-desenvolvedores).

### Passo 3: Coloque na pasta Mods
1. Extraia o zip. Você terá uma pasta chamada **`FarmClear`** contendo `FarmClear.dll` e `manifest.json`.
2. Copie essa pasta para dentro da pasta **`Mods`** do jogo:
   - **Steam (padrão):** `C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\Mods`
   - **GOG:** `C:\Program Files (x86)\GOG Galaxy\Games\Stardew Valley\Mods`
   - Dica na Steam: clique com o botão direito no jogo → *Gerenciar* → *Procurar arquivos locais*.
3. O resultado final deve ficar assim:
   ```
   Stardew Valley/
   └── Mods/
       └── FarmClear/
           ├── FarmClear.dll
           └── manifest.json
   ```
   ❌ Errado: `Mods/FarmClear/FarmClear/manifest.json` (pasta dupla).

### Passo 4: Jogue
1. Abra o jogo **pelo SMAPI**.
2. No console preto procure a linha do FarmClear carregado sem erros.
3. Carregue seu save e pressione **F8**.

## 🎮 Como usar
1. Carregue o save e vá até a área que quer limpar (o raio é calculado **a partir de onde você está**).
2. Pressione **F8** para abrir o painel.
3. Escolha o raio: **5**, **8** ou **15**.
4. Marque ou desmarque as categorias com os checkboxes.
5. Clique em **Analisar**. A área aparece destacada no mapa e o painel mostra a contagem de itens.
6. Confira os números e clique em **Limpar área selecionada**.

💡 **Dica:** faça backup do save antes da primeira limpeza grande (pasta `%AppData%\StardewValley\Saves`).

## 🧹 O que é removido e o que é protegido

| Categoria | Removida com | Observação |
|---|---|---|
| 🌳 Árvores comuns | Machado | Mudas (estágio 0/1) às vezes falham |
| 🪨 Pedras | Picareta | |
| 🌿 Ervas daninhas | Machado | |
| 🪵 Galhos | Machado | Galhos pequenos (IDs 294/295) |
| 🌱 Grama | Remoção direta | Não gera fibra (intencional, é mais rápido) |

**Sempre protegidos (nunca são tocados):**
- Árvores frutíferas
- Solo cultivado (HoeDirt) e plantações
- Pisos e caminhos
- Baús, máquinas, cercas e qualquer objeto colocado por você
- Resource clumps (troncos/pedras gigantes e culturas gigantes)

## ⚙️ Configuração
Na primeira execução o mod cria `config.json` dentro da pasta `Mods/FarmClear`.

```json
{
  "ToggleKey": "F8"
}
```
Troque por qualquer tecla, por exemplo `"F7"`, e reinicie o jogo.

## 💻 Comandos de console
Digite no console preto do SMAPI:

| Comando | O que faz |
|---|---|
| `farmclear ui` | Abre/fecha a interface |
| `farmclear nearby <raio>` | Define a área ao redor do jogador (raio 2 a 20) |
| `farmclear preview <x> <y> <l> <h>` | Define a área por coordenadas |
| `farmclear scan` | Analisa a área sem modificar nada |
| `farmclear clear confirm` | Executa a limpeza com as opções atuais da interface |
| `farmclear cancel` | Cancela a operação |

## 🛠️ Problemas comuns

| Problema | Solução |
|---|---|
| F8 não abre nada | Confirme que o jogo foi aberto **pelo SMAPI** e que o save está carregado. Veja se há erro do FarmClear no console |
| Mod não aparece no console | A pasta está duplicada (`Mods/FarmClear/FarmClear`) ou falta o `manifest.json` |
| "Needs SMAPI 4.5.2 or later" | Atualize o SMAPI em smapi.io |
| Árvores não somem | Provavelmente são mudas. Tente de novo ou use o machado manualmente |
| Nada é removido | Verifique se tem machado/picareta no inventário e se marcou as categorias |
| Tecla F8 conflita com outro mod | Mude `ToggleKey` no `config.json` |

Ainda com problema? Abra uma **[Issue](../../issues)** e cole o log do SMAPI (veja como em https://smapi.io/log).

## 🔨 Como compilar (para desenvolvedores)
Pré-requisitos: **.NET 6 SDK** e o Stardew Valley instalado.

```bash
git clone https://github.com/celiorobertomello05/FarmClear.git
cd FarmClear
dotnet build -c Release
```
O pacote `Pathoschild.Stardew.ModBuildConfig` detecta o jogo automaticamente e copia o mod para `Mods/FarmClear`. Para um caminho personalizado, defina `<GamePath>` no `.csproj`. O zip pronto para distribuição é gerado em `bin/Release/net6.0/`.

## 📜 Histórico de versões
- **1.2.0**: Remove tocos e troncos grandes, pedregulhos e meteoritos; botão Drops (chance do jogo / aumentada / sempre) e opções `DropMode` e `DropBoostMultiplier` no config.
- **1.1.2**: Revisão dos drops: árvore dá madeira, seiva, semente do tipo, madeira de lei e musgo, toco só madeira, tapper devolvido; nós de minério dão minério/gema; "coletar drops" desligado deixa cair no chão; colher inclui frutas de árvores frutíferas; contagem de rebrote corrigida.
- **1.1.1**: Parar o tempo congela a Caçada de Ovos; velocidade reaplicada em festivais.
- **1.0 a 1.1.0**: Abas Fazenda, Área, Repor, Tempo, Jogador, Pesca e Teleporte; arar com argila; crescer, colher e regar; bônus das pedras; botões A-/A+.
- **0.4.1**: Grama como categoria, checkboxes por categoria, layout reorganizado.
- **0.4.0**: Interface visual integrada ao jogo (F8), overlay no mapa, análise visual.
- **0.3.3**: Correção experimental: usa as ferramentas reais do jogador.
- **0.3.2**: Versão com NullReferenceException em ferramentas criadas pelo mod.

Documentação antiga em texto: [README-PT-BR.md](README-PT-BR.md).

## 📄 Licença
[MIT](LICENSE): use, modifique e distribua à vontade.

---

## English summary
**FarmClear** is a SMAPI mod for Stardew Valley (PC, 1.6+, original game only). It is a fan-made mod: it contains no pirated content and does not support piracy. Stardew Valley is created by Eric Barone (ConcernedApe). Great game, go buy it! Press **F8** to open an in-game panel, pick a radius (5/8/15), tick which categories to remove (trees, stones, weeds, twigs, grass), press **Analyze**, then **Clear selected area**.

**Install:** 1) Install [SMAPI](https://smapi.io) 4.5.2+. 2) Download `FarmClear-1.2.0.zip` from [Releases](../../releases). 3) Extract the `FarmClear` folder into `Stardew Valley/Mods`. 4) Launch the game via SMAPI and press F8.

Requires an axe (trees, weeds, twigs) and pickaxe (stones) in your inventory. Fruit trees, tilled soil, placed objects, floors and giant resource clumps are never touched. Back up your save before large clears.
