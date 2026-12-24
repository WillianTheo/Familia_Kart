# Kart da Família — Unity

Recriação 3D do Kart da Família em Unity 6, feita para compilar na nuvem
(Unity Build Automation). A versão do navegador continua existindo; esta é a
versão com gráficos 3D de verdade.

**Prioridade de plataforma: Android primeiro** (app instalável), depois PC
(Windows/WebGL) e, no futuro, iOS.

> **Estado honesto:** este projeto **nunca foi compilado no editor Unity**
> (não há Unity neste ambiente) e **ninguém jogou esta versão ainda**. O
> código foi escrito e revisado por leitura, com uma conferência estrutural
> (`python3 tools/check_project.py`), mas o primeiro build na nuvem é também
> o primeiro teste de compilação de verdade — pode falhar, e a correção sai
> da mensagem de erro do log. Nada abaixo deve ser lido como "funciona":
> é o que o código tenta entregar, a confirmar no APK instalado.

## O que o código tenta entregar nesta primeira versão

- Circuito do Quintal em 3D com visual de diorama de brinquedo estilo
  Link's Awakening (remake): paleta pastel saturada, árvores fofas em cachos
  de esferas (algumas floridas), casinhas com telhado colorido envernizado,
  janelas acesas, floreiras e cerquinha branca, arbustos, flores e tufos de
  grama, cones gordinhos com faixa branca, portal de largada listrado com
  bandeirinhas, colinas e montanhas em camadas com neve, nuvens de algodão,
  sol quente com sombras suaves, luz ambiente de hemisfério, neblina azul-ceu,
  câmera de perseguição mais alta com FOV fechado e vinheta suave nos cantos.
- Os 12 pilotos da família em karts de brinquedo envernizados e arredondados,
  com pilotos chibi (cabeça grande, olhos com brilho, bochechas rosadas),
  montados por código, com as cores e traços de cada um (barba grande do
  Willian, barba ralinha do Ellyan, óculos do José e da Vaine, mechas roxas
  da Vaine, Guri cinza frio, Mimita tricolor com preto predominante, Luna
  cinza-e-branca, Gaia preto de olhos amarelos, gorro do Gabi etc.).
- Seleção de piloto + dificuldade (50cc / 100cc / 150cc).
- Corrida com 8 karts (você + 7 IA), contagem regressiva, 3 voltas,
  posições ao vivo, resultado final e correr de novo.
- Direção arcade com derrapagem e mini-turbo (segure a direção numa curva
  em velocidade e solte), aceleração/freio/ré, colisões entre karts e
  fora-de-pista suave (grama só segura um pouco).
- Atributos por piloto balanceados e levemente diferentes (VEL/ACE/DIR/PESO,
  todos somando 28 — mesma tabela da versão do navegador).
- Efeito elástico por dificuldade: a IA ajusta o ritmo pela distância.
- Os seis itens customizados: aguinha azul (turbo), aguinha de planta
  (poça escorregadia), sachê (teleguiado), mão do amor (invencibilidade),
  miado (encolhe os rivais) e cochilo (rival dorme), com caixinhas de sachê
  na pista e roleta por posição.
- **Resgate e sentido errado:** kart que sai demais da pista ou fica travado
  é recolocado na pista (respawn); andar na contramão por um tempo mostra
  "SENTIDO ERRADO!" no HUD, com som de aviso.
- **Som 100% procedural** (nenhum arquivo de áudio): música de menu e de
  corrida sintetizadas, motor, derrapagem, itens, contagem, posições etc.,
  com **botão "Som: ligado/desligado"** no menu e na pausa — a escolha fica
  salva no aparelho.
- **Controles de toque multi-touch** em paisagem: direção à esquerda;
  acelerar, freio e item à direita; **botão de pausa** no topo central.
  Os botões são lidos dedo a dedo (não é botão de IMGUI), então segurar o
  acelerador e virar ao mesmo tempo — o básico de um kart — deve funcionar
  com dois dedos. A corrida também pausa sozinha se o app perder o foco.
- Teclado (setas/WASD + Espaço/E, Esc/P pausa) e gamepad pelo Input legado,
  incluindo DualSense no PC e no Android (analógico esquerdo, ✕ acelera,
  ○/□ freia, R1/L1 item, Options pausa).
- Qualidade adaptativa no celular: sombras leves, resolução controlada,
  60 fps alvo, tela sempre em paisagem e sem apagar durante a corrida.
- Ícone do app guardado em texto, em `Assets/Icons/AppIcon.png.b64.txt`
  (base64, para o repositório só ter arquivos de texto); o
  `BuildScripts.cs` decodifica e gera `Assets/Icons/AppIcon.png` antes de
  cada build e aplica o ícone (legado em todos os tamanhos + adaptativo no
  Android). O PNG gerado fica fora do Git (`.gitignore`).
- Passada de correção de bugs feita por leitura de código (sem editor):
  multi-touch de verdade, pausa, respawn/sentido errado e o ícone nos
  builds da nuvem (ver abaixo). Tudo isso ainda precisa do teste no aparelho.

Tudo é procedural/primitivas com materiais coloridos: nenhum asset externo,
nenhuma arte de terceiros. A cena principal se monta por código na
inicialização (`GameBootstrap`), então não há prefabs para quebrar.

## Abrir no Unity Hub (opcional, para testar local)

1. Instale o Unity Hub e o editor **Unity 6 LTS** (o projeto mira
   `6000.0.23f1`; qualquer 6000.0.x abre, o Hub oferece instalar a versão
   exata se faltar).
2. No Hub: **Add project from disk** → selecione esta pasta.
3. Abra `Assets/Scenes/Main.unity` e aperte Play.

Ao abrir, o Unity completa sozinho os arquivos que faltam em
`ProjectSettings/` (InputManager, QualitySettings etc.) com os padrões —
inclusive os eixos legados `Horizontal`/`Vertical` do gamepad. É por isso
que eles não estão no repositório.

## Build Android na nuvem (Unity Build Automation)

O repositório já está no GitHub e o target Android já está configurado
(branch `main`, versão do Unity detectada do projeto, keystore de debug,
saída APK, Bundle ID `com.familia.kartdafamilia`).

### ⚠️ Configurar o ícone: campo Pre-Export (uma vez só)

O build padrão do dashboard **não chama** `BuildScripts.BuildAndroidApk`,
então sem este passo o APK sai com o **ícone padrão do Unity** (o PNG do
ícone nem existe no repositório — é gerado do base64 durante o build).

No dashboard: **DevOps → Build Automation → target Android → Advanced
settings → Pre-Export Method Name**, cole exatamente:

```
BuildScripts.PreExport
```

Isso roda no editor da nuvem antes da exportação: gera o PNG do base64 e
aplica o ícone. Se o ícone falhar por qualquer motivo, ele só registra um
aviso no log e o build continua. (Como rede de segurança, um
`IPreprocessBuildWithReport` no mesmo arquivo também tenta aplicar o ícone
em qualquer build de player — mas configure o Pre-Export mesmo assim, é o
caminho garantido e o que aparece no log como `[KartFamilia] Icone...`.)

### Rodar e instalar

1. Clique em **Build** no target Android e aguarde. Se falhar, o log mostra
   o primeiro erro de compilação de verdade do projeto — mande o trecho do
   erro para correção.
2. Ao terminar, baixe o APK dos artefatos do build.
3. No celular Android: transfira o APK, permita "instalar apps de fontes
   desconhecidas" para o app que abrir o arquivo e instale. O jogo abre em
   paisagem, com os botões de toque.

Detalhes do projeto Android já configurados (valem também para o build
padrão do dashboard, sem método customizado):

- **Package name**: `com.familia.kartdafamilia` (depois de publicar na Play
  Store ele não pode mais mudar).
- Arquitetura **ARM64** com **IL2CPP**, Android mínimo **API 24**
  (Android 7+), target SDK automático (maior instalado na nuvem) — tudo
  explícito em `ProjectSettings/ProjectSettings.asset`.
- Cena de build: `Assets/Scenes/Main.unity`
  (`ProjectSettings/EditorBuildSettings.asset`).
- APK de debug instala sem assinatura própria. Para publicar na Play Store
  depois, será preciso criar uma keystore de release e guardar a senha com
  cuidado (perder a keystore = não conseguir atualizar o app).
- Para AAB (formato da Play Store), crie outro target com método
  customizado `BuildScripts.BuildAndroidAab` e o mesmo Pre-Export acima.
  Sem keystore de release configurada, o AAB sai assinado com a de debug
  (a Play recusa; serve só para testar o pacote).

## O que testar primeiro no Android

Nesta ordem, no aparelho de verdade — é o que só o celular confirma:

1. **Instala e abre** sem fechar sozinho; abre em **paisagem** e o **ícone**
   na gaveta é o Guri no kart (não o cubo do Unity), com recorte decente.
2. **Menu**: escolher piloto e dificuldade responde ao toque; "CORRER!"
   começa a contagem.
3. **Multi-touch**: segurar ACELERA com um dedo e virar com outro ao mesmo
   tempo; freio/ré e botão de item com o acelerador segurado.
4. **Pausa**: botão no topo pausa e retoma; sair do app e voltar não
   despausa sozinho no meio da corrida.
5. **Som**: música/efeitos audíveis, botão "Som: ligado/desligado" funciona
   e a escolha continua valendo ao reabrir o app.
6. **Corrida completa**: 3 voltas, posições mudando, resultado final e
   correr de novo; sair da pista recoloca o kart (respawn) e contramão
   mostra "SENTIDO ERRADO!".
7. **Desempenho**: fluidez, aquecimento e se a tela apaga no meio.
8. Se tiver **gamepad/DualSense** no celular: analógico, ✕/○/R1 e pausa.

Qualquer problema: foto da tela ou descrição do que aconteceu (e em que
momento) vale mais que qualquer teste interno.

## PC e Web (scripts prontos para depois)

Os métodos já existem em `Assets/Editor/BuildScripts.cs` e funcionam como
build targets no Build Automation do mesmo jeito (com o mesmo Pre-Export):

- `BuildScripts.BuildWindows` → executável Windows 64-bit.
- `BuildScripts.BuildWebGL` → pasta WebGL para hospedar/jogar no navegador.

## iOS (futuro)

O método `BuildScripts.BuildIOS` gera o projeto Xcode, mas app instalável no
iPhone exige **conta Apple Developer** (US$ 99/ano), certificados e
provisioning profiles configurados no Build Automation, e distribuição via
TestFlight/App Store. Fica para depois do Android e do PC.

## Estrutura

```
Assets/
  Scenes/Main.unity          cena mínima (só o bootstrap)
  Icons/AppIcon.png.b64.txt  ícone do app em base64 (PNG gerado no build)
  Editor/BuildScripts.cs     métodos de build/CI + Pre-Export do ícone
  Scripts/
    Bootstrap/               monta o jogo e ajusta a qualidade
    Data/                    pilotos, atributos, dificuldades, materiais
    Track/                   spline da pista e construção do cenário
    Kart/                    física arcade, respawn/sentido errado e visual
    AI/                      IA e efeito elástico
    Items/                   caixinhas e os seis itens
    Race/                    corrida, menus, HUD, pausa e botão de som
    Input/                   teclado, gamepad e toque multi-touch
    Audio/                   música e efeitos 100% sintetizados + mudo
    Camera/                  câmera de perseguição
Packages/manifest.json       só módulos embutidos do Unity
ProjectSettings/             versão, player settings e cena de build
tools/check_project.py       conferência estrutural sem o editor
```

## Estado honesto de testes

- **Não foi compilado no editor Unity** neste ambiente (não há Unity aqui).
  O código foi revisado e conferido estruturalmente com
  `python3 tools/check_project.py` (arquivos, .meta/GUIDs, referências da
  cena e balanceamento de chaves), mas o primeiro build na nuvem é também o
  primeiro teste de compilação de verdade — se aparecer erro de compilação
  no log do Build Automation, ele é corrigível a partir da mensagem.
- Sensação de direção, desempenho no celular, recorte do ícone e os botões
  de toque só dá para confirmar jogando o APK no aparelho.

## Próximos passos sugeridos

1. Colar `BuildScripts.PreExport` no Pre-Export do target Android e rodar
   o build; corrigir o que o log apontar, se apontar.
2. Instalar no celular e passar pela lista de testes acima.
3. Portar as outras 11 pistas e os easter eggs da versão do navegador.
4. 2 jogadores no PC e copas por mundo.
