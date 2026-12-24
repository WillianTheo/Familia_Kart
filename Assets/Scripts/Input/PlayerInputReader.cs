using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Entrada do jogador: teclado (setas/WASD), gamepad legado
    /// (inclui DualSense no PC/Android) e botoes de toque preenchidos pelo HUD.
    /// </summary>
    public static class PlayerInputReader
    {
        // Preenchidos pelo HUD de toque a cada frame.
        public static bool TouchLeft, TouchRight, TouchGas, TouchBrake, TouchItem;
        static bool _itemWasDown;

        public static void Read(KartController player, ItemManager items)
        {
            float steer = 0f;
            float throttle = 0f;

            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) steer -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) steer += 1f;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) throttle += 1f;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) throttle -= 1f;

            // Gamepad (Input legado): analogico esquerdo, gatilhos/eixos e botoes.
            float axisX = SafeAxis("Horizontal");
            if (Mathf.Abs(axisX) > 0.18f) steer = axisX;
            float axisY = SafeAxis("Vertical");
            if (axisY > 0.25f) throttle = Mathf.Max(throttle, axisY);
            if (axisY < -0.25f) throttle = Mathf.Min(throttle, axisY);
            // Botoes comuns: A/Cross acelera, B/Circle ou X/Square freia.
            if (Input.GetKey(KeyCode.JoystickButton0)) throttle = 1f;
            if (Input.GetKey(KeyCode.JoystickButton1) || Input.GetKey(KeyCode.JoystickButton2)) throttle = -1f;

            if (TouchLeft) steer = -1f;
            if (TouchRight) steer = 1f;
            if (TouchGas) throttle = 1f;
            if (TouchBrake) throttle = -1f;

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
