using System;
using System.Collections.Generic;
using Godot;

namespace Spirewise;

public static class Badges
{
	public const string NodeName = "SpireWise_Badge";

	public static readonly Color Good = new Color(0.44f, 0.81f, 0.54f);

	public static readonly Color Bad = new Color(0.89f, 0.45f, 0.37f);

	public static readonly Color Gold = new Color(0.85f, 0.7f, 0.37f);

	public static readonly Color Muted = new Color(0.75f, 0.73f, 0.68f);

	private static readonly List<WeakReference<Control>> Live = new List<WeakReference<Control>>();

	private const string CardMeta = "sw_card";

	private static bool _sweeping;

	public static Color Tone(double x)
	{
		if (!(x >= 0.005))
		{
			if (!(x <= -0.005))
			{
				return Muted;
			}
			return Bad;
		}
		return Good;
	}

	public static string Pct(double x)
	{
		return ((x >= 0.0) ? "+" : "−") + Math.Abs(x * 100.0).ToString("0.0") + "%";
	}

	public static PanelContainer Attach(Node parent, string text, Color color, bool highlight, float y, int fontSize = 26, float width = 200f, Node? scope = null, string? cardId = null, string? detail = null, Color? detailColor = null)
	{
		Remove(parent);
		PanelContainer panelContainer = new PanelContainer
		{
			Name = "SpireWise_Badge",
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		StyleBoxFlat styleBoxFlat = new StyleBoxFlat
		{
			BgColor = new Color(0.08f, 0.09f, 0.11f, 0.88f),
			BorderColor = (highlight ? Gold : new Color(0.3f, 0.32f, 0.38f)),
			ContentMarginLeft = 10f,
			ContentMarginRight = 10f,
			ContentMarginTop = 3f,
			ContentMarginBottom = 5f
		};
		styleBoxFlat.SetBorderWidthAll((!highlight) ? 1 : 3);
		styleBoxFlat.SetCornerRadiusAll(10);
		panelContainer.AddThemeStyleboxOverride("panel", styleBoxFlat);
		Label label = new Label
		{
			Text = text,
			HorizontalAlignment = HorizontalAlignment.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		label.AddThemeFontSizeOverride("font_size", fontSize);
		Loc.Font(label);
		label.AddThemeColorOverride("font_color", color);
		label.AddThemeConstantOverride("outline_size", 6);
		label.AddThemeColorOverride("font_outline_color", Colors.Black);
		if (detail == null)
		{
			panelContainer.AddChild(label, forceReadableName: false, Node.InternalMode.Disabled);
		}
		else
		{
			VBoxContainer vBoxContainer = new VBoxContainer
			{
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			vBoxContainer.AddThemeConstantOverride("separation", 0);
			vBoxContainer.AddChild(label, forceReadableName: false, Node.InternalMode.Disabled);
			Label label2 = new Label
			{
				Text = detail,
				HorizontalAlignment = HorizontalAlignment.Center,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			label2.AddThemeFontSizeOverride("font_size", Math.Max(14, (int)((float)fontSize * 0.75f)));
			Loc.Font(label2);
			label2.AddThemeColorOverride("font_color", detailColor ?? Muted);
			label2.AddThemeConstantOverride("outline_size", 5);
			label2.AddThemeColorOverride("font_outline_color", Colors.Black);
			vBoxContainer.AddChild(label2, forceReadableName: false, Node.InternalMode.Disabled);
			panelContainer.AddChild(vBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
		}
		panelContainer.CustomMinimumSize = new Vector2(width, 0f);
		panelContainer.Visible = Settings.Current.Enabled;
		parent.AddChild(panelContainer, forceReadableName: false, Node.InternalMode.Disabled);
		panelContainer.Position = new Vector2((0f - width) / 2f, y);
		if (scope != null)
		{
			WeakReference<PanelContainer> weak = new WeakReference<PanelContainer>(panelContainer);
			scope.TreeExiting += delegate
			{
				if (weak.TryGetTarget(out PanelContainer target2) && GodotObject.IsInstanceValid(target2))
				{
					target2.QueueFree();
				}
			};
		}
		if (cardId != null)
		{
			panelContainer.SetMeta("sw_card", cardId);
		}
		EnsureSweep();
		lock (Live)
		{
			Live.RemoveAll((WeakReference<Control> w) => !w.TryGetTarget(out Control target) || !GodotObject.IsInstanceValid(target));
			Live.Add(new WeakReference<Control>(panelContainer));
			return panelContainer;
		}
	}

	public static void Remove(Node parent, string name = "SpireWise_Badge")
	{
		Node nodeOrNull = parent.GetNodeOrNull(name);
		if (nodeOrNull != null)
		{
			parent.RemoveChild(nodeOrNull);
			nodeOrNull.QueueFree();
		}
	}

	private static void EnsureSweep()
	{
		if (!_sweeping && Engine.GetMainLoop() is SceneTree sceneTree)
		{
			_sweeping = true;
			sceneTree.ProcessFrame += Sweep;
		}
	}

	private static void Sweep()
	{
		List<Control> list = new List<Control>();
		lock (Live)
		{
			foreach (WeakReference<Control> item in Live)
			{
				if (item.TryGetTarget(out var target) && GodotObject.IsInstanceValid(target) && target.HasMeta("sw_card"))
				{
					Node parent = target.GetParent();
					object obj = parent?.GetType().GetProperty("CardModel")?.GetValue(parent);
					if (obj?.GetType().GetProperty("Id")?.GetValue(obj)?.ToString() != (string)target.GetMeta("sw_card"))
					{
						list.Add(target);
					}
				}
			}
		}
		foreach (Control item2 in list)
		{
			item2.QueueFree();
		}
	}

	public static void Track(Control c)
	{
		lock (Live)
		{
			Live.RemoveAll((WeakReference<Control> w) => !w.TryGetTarget(out Control target) || !GodotObject.IsInstanceValid(target));
			Live.Add(new WeakReference<Control>(c));
		}
	}

	public static void SetAllVisible(bool visible)
	{
		lock (Live)
		{
			foreach (WeakReference<Control> item in Live)
			{
				if (item.TryGetTarget(out var target) && GodotObject.IsInstanceValid(target))
				{
					target.Visible = visible;
				}
			}
		}
	}
}
