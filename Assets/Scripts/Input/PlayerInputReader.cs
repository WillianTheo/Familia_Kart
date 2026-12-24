using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Entrada do jogador: teclado (setas/WASD), gamepad legado
    /// (inclui DualSense no PC/Android) e botoes de toque na tela.
    ///
    /// O toque e lido de Input.touches com teste de retangulo, NAO de
    /// GUI.RepeatButton: o IMGUI tem um unico controle "quente" e nao
    /// sustenta dois botoes ao mesmo tempo - segurar ACELERA e virar junto
    /// (o basico de um kart) nao funcionava. Os retangulos abaixo sao a
    /// fonte unica: o HUD desenha neles e PollTouch testa os dedos neles.
    /// Coordenadas logicas do HUD (origem no canto superior esquerdo).
    /// </summary>
    public static class PlayerInputReader
    {
        public static bool TouchLeft, TouchRight, TouchGas, TouchBrake, TouchItem;
        public static bool TouchPausePressed; // borda, vale por um frame
        static bool _itemWasDown;
        static Vector4 _safeInsets; // esquerda, topo, direita, base (logico)
        static int _safeInsetsFrame = -1;

        public static float HudScale()
        {
            return Mathf.Max(0.55f, Screen.height / 720f);
        }

        public static float HudWidth() { return Screen.width / HudScale(); }
        public static float HudHeight() { return Screen.height / HudScale(); }

        // Area segura (notch/cantos arredondados/barra de gestos) em
        // unidades logicas do HUD: x=esquerda, y=topo, z=direita,
        // w=base. Screen.safeArea tem origem embaixo; o HUD, em cima.
        // Cache por frame: PollTouch e o desenho usam o mesmo valor.
        public static Vector4 SafeInsets()
        {
            if (_safeInsetsFrame == Time.frameCount) return _safeInsets;
            _safeInsetsFrame = Time.frameCount;
            Rect sa = Screen.safeArea;
            if (sa.width <= 0f || sa.height <= 0f
                || Screen.width <= 0 || Screen.height <= 0)
            {
                _safeInsets = Vector4.zero;
                return _safeInsets;
            }
            float scale = HudScale();
            _safeInsets = new Vector4(
                Mathf.Max(0f, sa.xMin / scale),
                Mathf.Max(0f, (Screen.height - sa.yMax) / scale),
                Mathf.Max(0f, (Screen.width - sa.xMax) / scale),
                Mathf.Max(0f, sa.yMin / scale));
            return _safeInsets;
        }

        // Botoes grandes nos cantos inferiores (paisagem): direcao a esquerda,
        // acelerar/freio/item a direita, pausa no topo central. Todos
        // recuados pela area segura para nao cair sob notch/gesto.
        public static Rect TouchRectLeft(float w, float h)
        {
            float bs = 118f;
            Vector4 s = SafeInsets();
            return new Rect(26f + s.x, h - bs - 26f - s.w, bs, bs);
        }

        public static Rect TouchRectRight(float w, float h)
        {
            float bs = 118f;
            Vector4 s = SafeInsets();
            return new Rect(26f + s.x + bs + 18f, h - bs - 26f - s.w, bs, bs);
        }

        public static Rect TouchRectBrake(float w, float h)
        {
            float bs = 118f;
            Vector4 s = SafeInsets();
            return new Rect(w - 26f - s.z - bs * 2f - 18f,
                h - bs - 26f - s.w, bs, bs);
        }

        public static Rect TouchRectGas(float w, float h)
        {
            float bs = 118f;
            Vector4 s = SafeInsets();
            return new Rect(w - 26f - s.z - bs, h - bs - 26f - s.w, bs, bs);
        }

        public static Rect TouchRectItem(float w, float h)
        {
            float bs = 118f;
            Vector4 s = SafeInsets();
            return new Rect(w - 26f - s.z - bs,
                h - bs - 26f - s.w - bs - 16f, bs, bs * 0.8f);
        }

        public static Rect TouchRectPause(float w, float h)
        {
            Vector4 s = SafeInsets();
            // Centro da area segura (notch de um lado so desloca o meio).
            float cx = (s.x + (w - s.z)) * 0.5f;
            return new Rect(cx - 34f, 12f + s.y, 68f, 56f);
        }

        // Sincroniza a borda do item com o dedo atual: chamado fora da
        // corrida/pausado, para segurar ITEM no menu/contagem/pausa nao
        // disparar o item no primeiro frame da corrida (Read nao roda
        // nesses estados e a borda ficava velha).
        public static void SyncItemEdge()
        {
            _itemWasDown = TouchItem;
        }

        public static void ClearTouch()
        {
            TouchLeft = TouchRight = TouchGas = TouchBrake = TouchItem = false;
            TouchPausePressed = false;
            // A borda do item tambem zera entre corridas: Read nao roda no
            // menu/contagem, entao um _itemWasDown velho engolia o primeiro
            // aperto da corrida seguinte.
            _itemWasDown = false;
        }

        static Vector2 ToHud(Vector2 screenPos)
        {
            // Por fracao da tela (nao por escala): com teto de
            // resolucao de renderizacao, posicao de toque e
            // Screen.width/height podiam estar em espacos diferentes
            // e o dedo caia deslocado do botao desenhado (build #9:
            // tocar em CORRER selecionava o cartao acima). Fracao da
            // tela mapeia o dedo para o mesmo retangulo logico que o
            // HUD desenhou, em qualquer resolucao/aspecto.
            float fx = Screen.width > 0 ? screenPos.x / Screen.width : 0f;
            float fy = Screen.height > 0 ? screenPos.y / Screen.height : 0f;
            return new Vector2(fx * HudWidth(), (1f - fy) * HudHeight());
        }

        /// <summary>Atualiza os botoes de toque a partir dos dedos na tela.</summary>
        public static void PollTouch()
        {
            SafeInsets(); // aquece o cache do frame p/ retangulos e desenho
            float w = HudWidth(), h = HudHeight();
            Rect left = TouchRectLeft(w, h), right = TouchRectRight(w, h);
            Rect brake = TouchRectBrake(w, h), gas = TouchRectGas(w, h);
            Rect item = TouchRectItem(w, h), pause = TouchRectPause(w, h);
            TouchLeft = TouchRight = TouchGas = TouchBrake = TouchItem = false;
            TouchPausePressed = false;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                Vector2 p = ToHud(t.position);
                if (left.Contains(p)) TouchLeft = true;
                if (right.Contains(p)) TouchRight = true;
                if (brake.Contains(p)) TouchBrake = true;
                if (gas.Contains(p)) TouchGas = true;
                if (item.Contains(p)) TouchItem = true;
                if (t.phase == TouchPhase.Began && pause.Contains(p)) TouchPausePressed = true;
            }

            // Mouse sempre (editor/PC e emulacao do toque no Android):
            // build #10 mostrou que Input.GetTouch pode nao entregar
            // nada no aparelho, mas o toque chega emulado como mouse.
            // Segurar e idempotente (mesmo retangulo), entao contar
            // dedo+mouse juntos nao muda o resultado.
            if (Input.GetMouseButton(0))
            {
                Vector2 p = ToHud(Input.mousePosition);
                if (left.Contains(p)) TouchLeft = true;
                if (right.Contains(p)) TouchRight = true;
                if (brake.Contains(p)) TouchBrake = true;
                if (gas.Contains(p)) TouchGas = true;
                if (item.Contains(p)) TouchItem = true;
                if (Input.GetMouseButtonDown(0) && pause.Contains(p)) TouchPausePressed = true;
            }
        }

        public static void Read(KartController player, ItemManager items)
        {
            // Prioridade entre dispositivos (antes o eixo do gamepad
            // sobrescrevia a tecla de direcao e o acelerador de um
            // dispositivo vencia o freio de outro): toque > teclado >
            // analogico na direcao; qualquer freio vence qualquer
            // acelerador. Com um dispositivo so, nada muda.
            float steer = 0f;
            float throttle = 0f;

            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) steer -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) steer += 1f;
            bool keyGas = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            bool keyBrake = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);

            // Gamepad (Input legado): analogico esquerdo, gatilhos/eixos e botoes.
            float axisX = SafeAxis("Horizontal");
            if (steer == 0f && Mathf.Abs(axisX) > 0.18f) steer = axisX;
            float axisY = SafeAxis("Vertical");
            if (axisY > 0.25f) throttle = axisY;
            // Freio analogico tambem e freio: vence qualquer acelerador
            // (antes tecla/botao/toque de acelerar sobrescrevia o eixo
            // negativo e o kart acelerava freando no analogico).
            bool axisBrake = axisY < -0.25f;
            if (axisBrake) throttle = axisY;
            // Botoes comuns: A/Cross acelera, B/Circle ou X/Square freia.
            bool padGas = Input.GetKey(KeyCode.JoystickButton0);
            bool padBrake = Input.GetKey(KeyCode.JoystickButton1)
                || Input.GetKey(KeyCode.JoystickButton2);

            if (!axisBrake && (keyGas || padGas || TouchGas)) throttle = 1f;
            if (keyBrake || padBrake || TouchBrake) throttle = -1f;

            // Toque: esquerda+direita juntas se anulam.
            if (TouchLeft || TouchRight)
                steer = (TouchRight ? 1f : 0f) - (TouchLeft ? 1f : 0f);

            player.SteerInput = Mathf.Clamp(steer, -1f, 1f);
            player.ThrottleInput = Mathf.Clamp(throttle, -1f, 1f);

            bool itemDown = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E)
                || Input.GetKey(KeyCode.Return)
                || Input.GetKey(KeyCode.JoystickButton5)  // R1/RB
                || Input.GetKey(KeyCode.JoystickButton4)  // L1/LB
                || Input.GetKey(KeyCode.JoystickButton3)  // Y/Triangle
                || TouchItem;
            if (itemDown && !_itemWasDown) items.UseItem(player);
            _itemWasDown = itemDown;
        }

        static float SafeAxis(string name)
        {
            try { return Input.GetAxisRaw(name); }
            catch { return 0f; }
        }
    }
}
