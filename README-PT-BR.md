FarmClear 0.4.1
===============

Limpa a fazenda por area com interface visual integrada ao Stardew Valley.
Selecione exatamente o que deseja remover antes de executar a limpeza.

COMO USAR
---------
1. Carregue seu save.
2. Pressione F8 (ou a tecla configurada em config.json) para abrir o painel.
3. Escolha o raio: Raio 5, Raio 8 ou Raio 15.
4. Marque ou desmarque as categorias que deseja remover (checkboxes).
5. Clique em "Analisar" para contar os elementos na area.
6. Confira os numeros e clique em "Limpar area selecionada".

CATEGORIAS DISPONIVEIS
-----------------------
[X] Arvores comuns   — removidas com performToolAction (machado)
[X] Pedras           — removidas com performToolAction (picareta)
[X] Ervas daninhas   — removidas com performToolAction (machado)
[X] Galhos           — IDs 294/295, removidos com performToolAction (machado)
[X] Grama            — removida diretamente (sem drops de fibra)

SEMPRE PROTEGIDOS (nao sao tocados)
-------------------------------------
- Arvores frutiferas
- Solo cultivado (HoeDirt)
- Pisos / pavimento
- Baos, maquinas, cercas e objetos colocados pelo jogador
- Resource clumps (pedras/troncos gigantes, culturas gigantes)

REQUISITOS
----------
- Machado no inventario do jogador (para arvores, ervas, galhos)
- Picareta no inventario (para pedras)
- A grama nao requer ferramenta

COMANDOS DE CONSOLE (compatibilidade com 0.3.x)
------------------------------------------------
farmclear ui                        — abre/fecha a interface
farmclear nearby <raio>             — define area em torno do jogador (raio 2-20)
farmclear preview <x> <y> <l> <h>  — define area por coordenadas
farmclear scan                      — analisa a area sem modificar nada
farmclear clear confirm             — executa a limpeza (usa as opcoes atuais da interface)
farmclear cancel                    — cancela a operacao

CONFIGURACAO
------------
Edite config.json (gerado na pasta do mod na primeira execucao) para trocar a tecla de atalho.
Exemplo: "ToggleKey": "F7"

OBSERVACOES
-----------
- Falhas em arvores comuns geralmente indicam mudas (estagio 0/1 de crescimento).
  Mudas podem precisar de mais de 30 golpes ou ter comportamento diferente no jogo.
- A grama e removida sem gerar fibra — comportamento intencional para limpeza rapida.
- Sempre teste em um save de backup antes de limpar areas grandes.
- Verifique o chao e o inventario para confirmar que os drops apareceram.

HISTORICO DE VERSOES
--------------------
0.4.1 — Grama incluida como categoria, checkboxes por categoria, layout reorganizado.
0.4.0 — Interface visual integrada ao jogo (F8), overlay no mapa, analise visual.
0.3.3 — Correcao experimental: usa as ferramentas reais do jogador.
0.3.2 — Versao com NullReferenceException em instancias de ferramentas criadas pelo mod.
