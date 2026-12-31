using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace Spirewise;

public sealed class RewindScreen
{
	private readonly CanvasLayer _layer;

	private readonly Tree _list;

	private readonly Label _status;

	private readonly Button _go;

	private readonly NMainMenu? _menu;

	private readonly List<Rewind.RunSnapshots> _runs;

	private TreeItem? _armed;

	private SceneTree? _tree;

	private bool _escWasDown = true;

	public static void Open(Node host)
	{
		try
		{
			new RewindScreen(host);
		}
		catch (Exception value)
		{
			Plugin.LogError($"rewind screen failed to open: {value}");
		}
	}

	private RewindScreen(Node host)
	{
		_menu = host as NMainMenu;
		_runs = Rewind.List();
		_layer = new CanvasLayer
		{
			Layer = 90,
			Name = "SpireWise_Rewind"
		};
		host.AddChild(_layer, forceReadableName: false, Node.InternalMode.Disabled);
		Control control = StatsScreen.FullRect(new Control
		{
			MouseFilter = Control.MouseFilterEnum.Stop
		});
		Loc.Theme(control);
		_layer.AddChild(control, forceReadableName: false, Node.InternalMode.Disabled);
		control.AddChild(StatsScreen.FullRect(new ColorRect
		{
			Color = new Color(0f, 0f, 0f, 0.6f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		}), forceReadableName: false, Node.InternalMode.Disabled);
		PanelContainer panelContainer = new PanelContainer();
		panelContainer.AddThemeStyleboxOverride("panel", StatsScreen.Box(new Color(0.07f, 0.08f, 0.1f, 0.97f), Badges.Gold));
		panelContainer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		panelContainer.OffsetLeft = 260f;
		panelContainer.OffsetTop = 80f;
		panelContainer.OffsetRight = -260f;
		panelContainer.OffsetBottom = -80f;
		control.AddChild(panelContainer, forceReadableName: false, Node.InternalMode.Disabled);
		VBoxContainer vBoxContainer = new VBoxContainer();
		vBoxContainer.AddThemeConstantOverride("separation", 10);
		panelContainer.AddChild(vBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
		HBoxContainer hBoxContainer = new HBoxContainer();
		hBoxContainer.AddChild(StatsScreen.Text("SpireWise · Rewind", 28, Badges.Gold), forceReadableName: false, Node.InternalMode.Disabled);
		hBoxContainer.AddChild(new Control
		{
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
		}, forceReadableName: false, Node.InternalMode.Disabled);
		hBoxContainer.AddChild(StatsScreen.Btn("Close  (Esc)", Close), forceReadableName: false, Node.InternalMode.Disabled);
		vBoxContainer.AddChild(hBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
		Label label = StatsScreen.Text(Loc.T("Pick a point in a recent solo run, then press Continue on the main menu to play on from there. \"Start\" is entering that floor; \"after\" is the reward screen after the fight. A rewound run is saved to your history as a custom run, so it stays out of community stats sites and SpireWise's Run Stats."), 17, Badges.Muted);
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		vBoxContainer.AddChild(label, forceReadableName: false, Node.InternalMode.Disabled);
		_list = new Tree
		{
			Columns = 3,
			HideRoot = true,
			ColumnTitlesVisible = true,
			SelectMode = Tree.SelectModeEnum.Row,
			SizeFlagsVertical = Control.SizeFlags.ExpandFill
		};
		_list.AddThemeFontSizeOverride("font_size", 18);
		_list.AddThemeFontSizeOverride("title_button_font_size", 18);
		_list.SetColumnTitle(0, Loc.T("Run / point"));
		_list.SetColumnTitle(1, Loc.T("Room"));
		_list.SetColumnTitle(2, Loc.T("Saved"));
		_list.SetColumnExpandRatio(0, 3);
		_list.ItemSelected += delegate
		{
			_armed = null;
			_go.Text = Loc.T("Rewind to selected point");
			_status.Text = "";
		};
		vBoxContainer.AddChild(_list, forceReadableName: false, Node.InternalMode.Disabled);
		HBoxContainer hBoxContainer2 = new HBoxContainer();
		_status = StatsScreen.Text((_runs.Count == 0) ? "No snapshots yet. They're saved as you play solo runs with SpireWise on." : "", 18, Colors.White);
		_status.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		_status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		hBoxContainer2.AddChild(_status, forceReadableName: false, Node.InternalMode.Disabled);
		_go = StatsScreen.Btn("Rewind to selected point", delegate
		{
			Go();
		});
		hBoxContainer2.AddChild(_go, forceReadableName: false, Node.InternalMode.Disabled);
		vBoxContainer.AddChild(hBoxContainer2, forceReadableName: false, Node.InternalMode.Disabled);
		Fill();
		_tree = host.GetTree();
		_tree.ProcessFrame += Poll;
	}

	private void Fill()
	{
		TreeItem parent = _list.CreateItem();
		bool flag = true;
		foreach (Rewind.RunSnapshots run in _runs)
		{
			TreeItem treeItem = _list.CreateItem(parent);
			DateTime localDateTime = DateTimeOffset.FromUnixTimeSeconds(run.StartTime).LocalDateTime;
			treeItem.SetText(0, Loc.F("{0} · A{1} · started {2}", RunHistoryStore.Pretty(run.Character), run.Ascension, localDateTime.ToString(Loc.Zh ? "MM-dd HH:mm" : "MMM d, HH:mm", CultureInfo.InvariantCulture)) + (Rewind.Rewound.Contains(run.StartTime) ? Loc.T(" · rewound") : ""));
			treeItem.SetText(2, run.Build);
			treeItem.SetCustomColor(0, Badges.Gold);
			treeItem.SetSelectable(0, selectable: false);
			treeItem.SetSelectable(1, selectable: false);
			treeItem.SetSelectable(2, selectable: false);
			treeItem.Collapsed = !flag;
			flag = false;
			foreach (Rewind.Snapshot snapshot in run.Snapshots)
			{
				TreeItem treeItem2 = _list.CreateItem(treeItem);
				treeItem2.SetText(0, Loc.F(snapshot.AfterRoom ? "Act {0} · floor {1} · after" : "Act {0} · floor {1} · start", snapshot.Act, snapshot.Floor));
				treeItem2.SetText(1, RunHistoryStore.Pretty(snapshot.Room));
				treeItem2.SetText(2, snapshot.SavedAt.ToString(Loc.Zh ? "MM-dd HH:mm:ss" : "MMM d, HH:mm:ss", CultureInfo.InvariantCulture));
				treeItem2.SetMetadata(0, $"{run.StartTime}|{snapshot.Path}");
			}
		}
	}

	private async Task Go()
	{
		TreeItem selected = _list.GetSelected();
		if (selected == null || selected.GetMetadata(0).VariantType == Variant.Type.Nil)
		{
			_status.Text = Loc.T("Select a point in a run first.");
			return;
		}
		if (_armed != selected)
		{
			_armed = selected;
			_go.Text = Loc.T("Click again to confirm");
			_status.Text = Loc.T("This replaces the save for that run with the selected point. Progress after it in that run is lost.");
			return;
		}
		string[] parts = selected.GetMetadata(0).AsString().Split('|', 2);
		Rewind.RunSnapshots runSnapshots = _runs.First((Rewind.RunSnapshots r) => r.StartTime.ToString() == parts[0]);
		Rewind.Snapshot snap = runSnapshots.Snapshots.First((Rewind.Snapshot s) => s.Path == parts[1]);
		_go.Disabled = true;
		string text = await Rewind.Restore(runSnapshots, snap);
		_go.Disabled = false;
		_armed = null;
		_go.Text = Loc.T("Rewind to selected point");
		if (text != null)
		{
			_status.Text = text;
			return;
		}
		try
		{
			_menu?.RefreshButtons();
		}
		catch (Exception ex)
		{
			Plugin.LogError("rewind: menu refresh failed: " + ex.Message);
		}
		Close();
	}

	private void Poll()
	{
		if (!GodotObject.IsInstanceValid(_layer))
		{
			Stop();
			return;
		}
		bool flag = Input.IsKeyPressed(Key.Escape);
		if (flag && !_escWasDown)
		{
			Close();
		}
		_escWasDown = flag;
	}

	private void Close()
	{
		Stop();
		if (GodotObject.IsInstanceValid(_layer))
		{
			_layer.QueueFree();
		}
	}

	private void Stop()
	{
		if (_tree != null)
		{
			_tree.ProcessFrame -= Poll;
		}
		_tree = null;
	}
}
