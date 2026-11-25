using UnityEngine;
using UnityEngine.InputSystem;

public static class PlayerInputs
{
    public static Vector2 GetMove(int player)
    {
        if (Countdown.InputLocked) return Vector2.zero;

        if (player < Gamepad.all.Count)
            return Gamepad.all[player].leftStick.ReadValue();

        var kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        Vector2 v = Vector2.zero;
        if (player == 0)
        {
            if (kb.aKey.isPressed) v.x -= 1;
            if (kb.dKey.isPressed) v.x += 1;
            if (kb.sKey.isPressed) v.y -= 1;
            if (kb.wKey.isPressed) v.y += 1;
        }
        else
        {
            if (kb.leftArrowKey.isPressed) v.x -= 1;
            if (kb.rightArrowKey.isPressed) v.x += 1;
            if (kb.downArrowKey.isPressed) v.y -= 1;
            if (kb.upArrowKey.isPressed) v.y += 1;
        }
        return Vector2.ClampMagnitude(v, 1f);

        
    }
    

    public static bool GetConfirmDown(int player)
    {
        if (Countdown.InputLocked) return false;

        if (player < Gamepad.all.Count)
            return Gamepad.all[player].buttonSouth.wasPressedThisFrame;

        var kb = Keyboard.current;
        if (kb == null) return false;
        return player == 0 ? kb.spaceKey.wasPressedThisFrame : kb.enterKey.wasPressedThisFrame;

        
    }
    

    public static bool GetCancelDown(int player)
    {
        if (Countdown.InputLocked) return false;

        if (player < Gamepad.all.Count)
            return Gamepad.all[player].buttonEast.wasPressedThisFrame;

        var kb = Keyboard.current;
        if (kb == null) return false;
        return player == 0 ? kb.qKey.wasPressedThisFrame : kb.rightShiftKey.wasPressedThisFrame;

        
    }
    

    // 右スティック（x = 左右, y = 上下）
    public static Vector2 GetRotate(int player)
    {
        if (Countdown.InputLocked) return Vector2.zero;

        if (player < Gamepad.all.Count)
            return Gamepad.all[player].rightStick.ReadValue();

        var kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        Vector2 v = Vector2.zero;
        if (player == 0)
        {
            if (kb.jKey.isPressed) v.x -= 1;
            if (kb.lKey.isPressed) v.x += 1;
            if (kb.kKey.isPressed) v.y -= 1;
            if (kb.iKey.isPressed) v.y += 1;
        }
        else
        {
            if (kb.numpad4Key.isPressed) v.x -= 1;
            if (kb.numpad6Key.isPressed) v.x += 1;
            if (kb.numpad5Key.isPressed) v.y -= 1;
            if (kb.numpad8Key.isPressed) v.y += 1;
        }
        return Vector2.ClampMagnitude(v, 1f);

        
    }
    

    // L/R（LB/RB）ボタンによる水平ひねり（Yaw用）
    // テスト用キーボード: 1P = U / O キー, 2P = テンキー 7 / 9 キー
    public static float GetLR(int player)
    {
        if (Countdown.InputLocked) return 0f;

        float val = 0f;
        if (player < Gamepad.all.Count)
        {
            var pad = Gamepad.all[player];
            if (pad.leftShoulder.isPressed) val -= 1f;
            if (pad.rightShoulder.isPressed) val += 1f;
            return val;
        }

        var kb = Keyboard.current;
        if (kb == null) return 0f;

        if (player == 0)
        {
            if (kb.uKey.isPressed) val -= 1f;
            if (kb.oKey.isPressed) val += 1f;
        }
        else
        {
            if (kb.numpad7Key.isPressed) val -= 1f;
            if (kb.numpad9Key.isPressed) val += 1f;
        }
        return val;

        
    }
    

    // 作成完了ボタン（コントローラーはStartボタン、キーボードは1P = F, 2P = 右Ctrl）
    public static bool GetReadyDown(int player)
    {
        if (Countdown.InputLocked) return false;

        if (player < Gamepad.all.Count)
            return Gamepad.all[player].startButton.wasPressedThisFrame;

        var kb = Keyboard.current;
        if (kb == null) return false;
        return player == 0 ? kb.fKey.wasPressedThisFrame : kb.rightCtrlKey.wasPressedThisFrame;

        
    }

    // ネタの回転モード: Xboxコントローラーの RT を押している間
    // （コントローラーがないときのテスト用: 1P = 左Shift, 2P = テンキー0）
    public static bool GetRotateHeld(int player)
    {
        if (Countdown.InputLocked) return false;

        if (player < Gamepad.all.Count)
            return Gamepad.all[player].rightTrigger.ReadValue() > 0.3f;

        var kb = Keyboard.current;
        if (kb == null) return false;
        return player == 0 ? kb.leftShiftKey.isPressed : kb.numpad0Key.isPressed;
    }

    // カメラのズーム: 十字キーの上 = +1（近づく）、下 = -1（遠ざかる）
    // （コントローラーがないときのテスト用: 1P = Z / X, 2P = テンキーの + / -）
    public static float GetZoom(int player)
    {
        if (Countdown.InputLocked) return 0f;

        if (player < Gamepad.all.Count)
        {
            var d = Gamepad.all[player].dpad;
            return (d.up.isPressed ? 1f : 0f) - (d.down.isPressed ? 1f : 0f);
        }

        var kb = Keyboard.current;
        if (kb == null) return 0f;
        if (player == 0) return (kb.zKey.isPressed ? 1f : 0f) - (kb.xKey.isPressed ? 1f : 0f);
        return (kb.numpadPlusKey.isPressed ? 1f : 0f) - (kb.numpadMinusKey.isPressed ? 1f : 0f);
    }
}