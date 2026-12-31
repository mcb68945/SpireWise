using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace Spirewise;

public static class MenuButtons
{
	public static void ReadyPostfix(object __instance)
	{
		try
		{
			Control menu = __instance as Control;
			VBoxContainer box;
			NMainMenuSubmenuStack stack;
			if (menu != null)
			{
				box = new VBoxContainer
				{
					Name = "SpireWise_MenuButtons"
				};
				box.AddThemeConstantOverride("separation", 8);
				box.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
				box.OffsetLeft = 24f;
				box.OffsetRight = 250f;
				box.OffsetTop = -120f;
				box.OffsetBottom = -24f;
				box.GrowVertical = Control.GrowDirection.Begin;
				box.AddChild(Styled(StatsScreen.Btn("SpireWise · Run Stats", delegate
				{
					StatsScreen.Open(menu);
				})), forceReadableName: false, Node.InternalMode.Disabled);
				box.AddChild(Styled(StatsScreen.Btn("SpireWise · Rewind", delegate
				{
					RewindScreen.Open(menu);
				})), forceReadableName: false, Node.InternalMode.Disabled);
				menu.AddChild(box, forceReadableName: false, Node.InternalMode.Disabled);
				if (menu is NMainMenu { SubmenuStack: not null } nMainMenu)
				{
					stack = nMainMenu.SubmenuStack;
					stack.Connect(NSubmenuStack.SignalName.StackModified, Callable.From(Sync));
					Sync();
				}
			}
			void Sync()
			{
				if (GodotObject.IsInstanceValid(box))
				{
					box.Visible = !stack.SubmenusOpen;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("menu buttons failed: " + ex.Message);
		}
	}

	private static Button Styled(Button b)
	{
		b.AddThemeStyleboxOverride("normal", StatsScreen.Box(new Color(0.08f, 0.09f, 0.11f, 0.88f), new Color(0.3f, 0.32f, 0.38f)));
		b.AddThemeStyleboxOverride("hover", StatsScreen.Box(new Color(0.12f, 0.13f, 0.16f, 0.95f), Badges.Gold));
		b.AddThemeStyleboxOverride("pressed", StatsScreen.Box(new Color(0.12f, 0.13f, 0.16f, 0.95f), Badges.Gold));
		b.AddThemeColorOverride("font_color", Badges.Gold);
		b.AddThemeColorOverride("font_hover_color", Colors.White);
		return b;
	}
}
