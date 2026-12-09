# 🌾 FarmClear

> Limpe sua fazenda do Stardew Valley em segundos: escolha um raio, marque o que quer remover e pronto. Tudo por uma interface dentro do jogo.
>
> *English: a SMAPI mod that clears debris, trees, stones, weeds and grass from your farm by area, using an in-game UI. See [English summary](#english-summary).*

![Versão](https://img.shields.io/badge/vers%C3%A3o-0.4.1-green) ![SMAPI](https://img.shields.io/badge/SMAPI-4.5.2%2B-blue) ![Licença](https://img.shields.io/badge/licen%C3%A7a-MIT-lightgrey)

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
- Abre um painel dentro do jogo (tecla **F8**).
- Você escolhe o **raio** da limpeza: 5, 8 ou 15 tiles ao redor do personagem.
- Você marca **só o que quer remover**: árvores, pedras, ervas daninhas, galhos e/ou grama.
- Botão **Analisar** mostra quantos itens existem na área *antes* de apagar qualquer coisa.
- Botão **Limpar área selecionada** executa a limpeza.
- Os drops (madeira, pedra, etc.) caem normalmente, porque o mod usa as suas ferramentas.

## 🧰 O que você precisa

| Requisito | Detalhe |
|---|---|
| **Stardew Valley** | Versão 1.6 ou superior (Steam, GOG, Xbox PC) no **PC** |
| **SMAPI** | Versão 4.5.2 ou superior, [download em smapi.io](https://smapi.io) |
| **Machado** | No inventário (para árvores, ervas e galhos) |
| **Picareta** | No inventário (para pedras) |
| Grama | Não precisa de ferramenta |

> ⚠️ **Não funciona em celular/console** (Android, iOS, Switch, PlayStation) por depender do SMAPI no PC.

## 📥 Como instalar (passo a passo)

### Passo 1: Instale o SMAPI (se ainda não tem)
1. Acesse **https://smapi.io** e clique em **Download**.
2. Extraia o arquivo baixado.
3. Execute `install on Windows.bat` (ou o instalador do seu sistema) e siga as instruções na tela.
4. Depois de instalado, abra o jogo pelo mesmo atalho de sempre (na Steam, o SMAPI é iniciado junto, conforme o guia em smapi.io). Uma janela preta de console deve aparecer junto com o jogo: isso significa que o SMAPI está funcionando.

### Passo 2: Baixe o FarmClear
1. Vá para a página de **[Releases](../../releases)** deste repositório.
2. Baixe o arquivo **`FarmClear-0.4.1.zip`** da versão mais recente.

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
O pacote `Pathoschild.Stardew.ModBuildConfig` detecta o jogo automaticamente e copia o mod para `Mods/FarmClear`. Para um caminho personalizado, defina `<GamePath>` no `.csproj`. O zip pronto para distribuição também é gerado em `bin/Release`.

## 📜 Histórico de versões
- **0.4.1**: Grama como categoria, checkboxes por categoria, layout reorganizado.
- **0.4.0**: Interface visual integrada ao jogo (F8), overlay no mapa, análise visual.
- **0.3.3**: Correção experimental: usa as ferramentas reais do jogador.
- **0.3.2**: Versão com NullReferenceException em ferramentas criadas pelo mod.

Documentação antiga em texto: [README-PT-BR.md](README-PT-BR.md).

## 📄 Licença
[MIT](LICENSE): use, modifique e distribua à vontade.

---

## English summary
**FarmClear** is a SMAPI mod for Stardew Valley (PC, 1.6+). Press **F8** to open an in-game panel, pick a radius (5/8/15), tick which categories to remove (trees, stones, weeds, twigs, grass), press **Analyze**, then **Clear selected area**.

**Install:** 1) Install [SMAPI](https://smapi.io) 4.5.2+. 2) Download `FarmClear-0.4.1.zip` from [Releases](../../releases). 3) Extract the `FarmClear` folder into `Stardew Valley/Mods`. 4) Launch the game via SMAPI and press F8.

Requires an axe (trees, weeds, twigs) and pickaxe (stones) in your inventory. Fruit trees, tilled soil, placed objects, floors and giant resource clumps are never touched. Back up your save before large clears.
