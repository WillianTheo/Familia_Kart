# Kart da Família — Unity

Recriação 3D do Kart da Família em Unity 6, feita para compilar na nuvem
(Unity Build Automation). A versão do navegador continua existindo; esta é a
versão com gráficos 3D de verdade.

**Prioridade de plataforma: Android primeiro** (app instalável), depois PC
(Windows/WebGL) e, no futuro, iOS.

## O que já está jogável nesta primeira versão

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
  montados por código, com as
  cores e traços de cada um (barba grande do Willian, barba ralinha do
  Ellyan, óculos do José e da Vaine, mechas roxas da Vaine, Guri cinza frio,
  Mimita tricolor com preto predominante, Luna cinza-e-branca, Gaia preto de
  olhos amarelos, gorro do Gabi etc.).
- Seleção de piloto + dificuldade (50cc / 100cc / 150cc).
- Corrida com 8 karts (você + 7 IA), contagem regressiva, 3 voltas,
  posições ao vivo, resultado final e correr de novo.
- Direção arcade com derrapagem e mini-turbo (segure a direção numa curva
  em velocidade e solte), aceleração/freio/ré, colisões entre karts e
  fora-de-pista suave (grama só segura um pouco).
- Atributos por piloto balanceados e levemente diferentes (VEL/ACE/DIR/PESO,
  todos somando 28 — mesma tabela da versão do navegador).
- Efeito elástico por dificuldade: a IA ajusta o ritmo pela distância.
- Os seis itens customizados funcionando: aguinha azul (turbo), aguinha de
  planta (poça escorregadia), sachê (teleguiado), mão do amor
  (invencibilidade), miado (encolhe os rivais) e cochilo (rival dorme),
  com caixinhas de sachê na pista e roleta por posição.
- Controles: toque na tela em paisagem (direção à esquerda; acelerar, freio
  e item à direita — botões grandes), teclado (setas/WASD + Espaço/E) e
  gamepad, incluindo DualSense no PC e no Android (analógico esquerdo,
  ✕ acelera, ○/□ freia, R1/L1 item).
- Qualidade adaptativa no celular: sombras leves, resolução controlada,
  60 fps alvo, tela sempre em paisagem e sem apagar durante a corrida.
- Ícone do app guardado em texto, em `Assets/Icons/AppIcon.png.b64.txt`
  (base64, para o repositório só ter arquivos de texto); o
  `BuildScripts.cs` decodifica e gera `Assets/Icons/AppIcon.png` antes de
  cada build e aplica o ícone automaticamente. O PNG gerado fica fora do
  Git (`.gitignore`).

Tudo é procedural/primitivas com materiais coloridos: nenhum asset externo,
nenhuma arte de terceiros. A cena principal se monta por código na
inicialização (`GameBootstrap`), então não há prefabs para quebrar.

## Abrir no Unity Hub (opcional, para testar local)

1. Instale o Unity Hub e o editor **Unity 6 LTS** (o projeto mira
   `6000.0.23f1`; qualquer 6000.0.x abre, o Hub oferece instalar a versão
   exata se faltar).
2. No Hub: **Add project from disk** → selecione esta pasta.
3. Abra `Assets/Scenes/Main.unity` e aperte Play.

## Primeiro build Android na nuvem (Unity Build Automation)

Pré-requisitos: conta Unity (você já tem) e um repositório Git com este
projeto (GitHub, GitLab ou Bitbucket). Suba a pasta inteira — o `.gitignore`
já exclui `Library/`, `Build/` etc.

1. Acesse o **Unity Dashboard** (dashboard.unity3d.com) e entre na sua
   organização (crie uma se ainda não tiver; o plano gratuito já serve para
   começar, com minutos de build mensais limitados).
2. Vá em **DevOps → Build Automation** (em contas novas pode aparecer como
   "Unity Build Automation" dentro de DevOps).
3. **Connect repository**: conecte sua conta do GitHub/GitLab/Bitbucket e
   escolha o repositório deste projeto e a branch principal.
4. Crie um **build target Android**:
   - Platform: **Android**
   - Unity version: a do projeto (6000.0.x LTS) ou "Use project version"
   - Build method (se o target pedir um método customizado):
     `BuildScripts.BuildAndroidApk` — gera APK com keystore de debug,
     instalável direto no celular.
   - Para AAB (formato da Play Store), crie outro target com
     `BuildScripts.BuildAndroidAab`.
5. Clique em **Build** no target e aguarde. Ao terminar, baixe o
   `KartDaFamilia.apk` dos artefatos do build.
6. No celular Android: transfira o APK, permita "instalar apps de fontes
   desconhecidas" para o app que abrir o arquivo e instale. O jogo abre em
   paisagem, com os botões de toque.

Detalhes do projeto Android já configurados:

- **Package name**: `com.familia.kartdafamilia` (sugerido; troque em
  Project Settings → Player → Android → Package Name se quiser outro —
  depois de publicar na Play Store ele não pode mais mudar).
- Arquitetura **ARM64** com IL2CPP, Android mínimo **API 24** (Android 7+).
- APK de debug instala sem assinatura própria. Para publicar na Play Store
  depois, será preciso criar uma keystore de release e guardar a senha com
  cuidado (perder a keystore = não conseguir atualizar o app).

## PC e Web (scripts prontos para depois)

Os métodos já existem em `Assets/Editor/BuildScripts.cs` e funcionam como
build targets no Build Automation do mesmo jeito:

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
  Editor/BuildScripts.cs     métodos de build para CI
  Scripts/
    Bootstrap/               monta o jogo e ajusta a qualidade
    Data/                    pilotos, atributos, dificuldades, materiais
    Track/                   spline da pista e construção do cenário
    Kart/                    física arcade e visual dos karts/pilotos
    AI/                      IA e efeito elástico
    Items/                   caixinhas e os seis itens
    Race/                    corrida, menus e HUD (com toque)
    Input/                   teclado, gamepad e toque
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
- Sensação de direção, desempenho no celular e os botões de toque só dá
  para confirmar jogando o APK no aparelho.

## Próximos passos sugeridos

1. Subir para um repositório e rodar o primeiro build Android (APK).
2. Instalar no celular, testar direção/toque/desempenho e ajustar.
3. Portar as outras 11 pistas e os easter eggs da versão do navegador.
4. Sons e música sintetizados, 2 jogadores no PC e copas por mundo.
