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

        public static float HudScale()
        {
            return Mathf.Max(0.55f, Screen.height / 720f);
        }

        public static float HudWidth() { return Screen.width / HudScale(); }
        public static float HudHeight() { return Screen.height / HudScale(); }

        // Botoes grandes nos cantos inferiores (paisagem): direcao a esquerda,
        // acelerar/freio/item a direita, pausa no topo central.
        public static Rect TouchRectLeft(float w, float h)
        {
            float bs = 118f;
            return new Rect(26f, h - bs - 26f, bs, bs);
        }

        public static Rect TouchRectRight(float w, float h)
        {
            float bs = 118f;
            return new Rect(26f + bs + 18f, h - bs - 26f, bs, bs);
        }

        public static Rect TouchRectBrake(float w, float h)
        {
            float bs = 118f;
            return new Rect(w - 26f - bs * 2f - 18f, h - bs - 26f, bs, bs);
        }

        public static Rect TouchRectGas(float w, float h)
        {
            float bs = 118f;
            return new Rect(w - 26f - bs, h - bs - 26f, bs, bs);
        }

        public static Rect TouchRectItem(float w, float h)
        {
            float bs = 118f;
            return new Rect(w - 26f - bs, h - bs - 26f - bs - 16f, bs, bs * 0.8f);
        }

        public static Rect TouchRectPause(float w, float h)
        {
            return new Rect(w / 2f - 34f, 12f, 68f, 56f);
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
            float scale = HudScale();
            // Toque/mouse tem origem embaixo; HUD, em cima.
            return new Vector2(screenPos.x / scale, (Screen.height - screenPos.y) / scale);
        }

        /// <summary>Atualiza os botoes de toque a partir dos dedos na tela.</summary>
        public static void PollTouch()
        {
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

            // Mouse como reserva (editor/PC, inclusive com tela de toque):
            // segurar no retangulo. touchCount==0 evita contar o toque de
            // verdade duas vezes (toque emula mouse no IMGUI/legado).
            if (Input.touchCount == 0 && Input.GetMouseButton(0))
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
            if (axisY < -0.25f) throttle = axisY;
            // Botoes comuns: A/Cross acelera, B/Circle ou X/Square freia.
            bool padGas = Input.GetKey(KeyCode.JoystickButton0);
            bool padBrake = Input.GetKey(KeyCode.JoystickButton1)
                || Input.GetKey(KeyCode.JoystickButton2);

            if (keyGas || padGas || TouchGas) throttle = 1f;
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
