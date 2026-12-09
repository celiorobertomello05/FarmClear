# FarmClear

Mod de **Stardew Valley** (SMAPI) que limpa a fazenda por área, com interface visual dentro do jogo.
*A SMAPI mod that clears your farm by area, with an in-game UI.*

## Instalação / Install
1. Instale o [SMAPI](https://smapi.io) (4.5.2 ou superior).
2. Baixe o zip na página de [Releases](../../releases) e extraia em `Stardew Valley/Mods/FarmClear`.
3. Abra o jogo, carregue o save e pressione **F8**.

## Uso
Escolha o raio (5, 8 ou 15), marque as categorias (árvores, pedras, ervas, galhos, grama), clique em **Analisar** e depois em **Limpar área selecionada**.

Sempre protegidos: árvores frutíferas, solo cultivado, pisos, baús, máquinas, cercas e objetos colocados, resource clumps.
Requer machado (árvores, ervas, galhos) e picareta (pedras) no inventário. **Faça backup do save antes de limpar áreas grandes.**

Tecla configurável em `config.json` (`"ToggleKey": "F7"`). Documentação completa: [README-PT-BR.md](README-PT-BR.md).

## Compilar / Build
```
dotnet build -c Release
```
Requer .NET 6 SDK e o jogo instalado (o `Pathoschild.Stardew.ModBuildConfig` detecta o caminho; para caminho customizado, defina `<GamePath>`).

## Licença
[MIT](LICENSE)
