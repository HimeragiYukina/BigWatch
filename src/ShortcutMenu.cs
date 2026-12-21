using UnityEngine;

namespace BigWatch;

// Opening the pause canvas alone leaves Rewired in gameplay mode. Follow the player's own
// menu transition first, then release the Unity pointer if the game re-locks it.
internal sealed class ShortcutMenu
{
    readonly WorldMenuManager manager;
    readonly PlayerCharacter player;
    readonly PlayerHead head;
    readonly bool bypass,menuMode,visible;
    readonly CursorLockMode locked;

    internal ShortcutMenu(WorldMenuManager manager,PlayerCharacter player)
    {
        this.manager=manager;
        this.player=player;
        head=player.head;
        bypass=head?.bypassUpdate==true;
        menuMode=ControlsManager.menuModeActive;
        locked=Cursor.lockState;
        visible=Cursor.visible;
    }

    internal void Open()
    {
        player.menu.SetMenuOpen(true);
        var pause=manager.pauseMenuForCurrentMode;
        if(!pause || !pause.isActiveAndEnabled) manager.OpenMenu();
        if(!ControlsManager.menuModeActive) ControlsManager.SetMenuMode(true);
        if(head!=null) head.bypassUpdate=true;
        CursorManager.SetFree();
        FreePointer();
        Plugin.TraceInput("opened",player);
    }

    internal static void FreePointer()
    {
        if(!Application.isFocused) return;
        if(Cursor.lockState!=CursorLockMode.None) Cursor.lockState=CursorLockMode.None;
        if(!Cursor.visible) Cursor.visible=true;
    }

    internal void Close(bool resume)
    {
        try
        {
            if(player && player.menu?.localHasMenuOpen==true)
            {
                player.menu.SetMenuOpen(false);
                player.menu.BlockActionsPostMenu();
            }
            if(resume && manager)
            {
                var pause=manager.pauseMenuForCurrentMode;
                if(pause && pause.isActiveAndEnabled) manager.CloseMenu();
            }
        }
        finally
        {
            if(player && head!=null) head.bypassUpdate=bypass;
            if(manager && ControlsManager.menuModeActive!=menuMode) ControlsManager.SetMenuMode(menuMode);
            if(manager && Application.isFocused)
            {
                if(locked==CursorLockMode.Locked) CursorManager.SetLocked();
                Cursor.lockState=locked;
                Cursor.visible=visible;
            }
            if(manager && player) Plugin.TraceInput("closed",player);
        }
    }
}
