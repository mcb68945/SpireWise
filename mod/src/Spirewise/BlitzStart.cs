using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Runs;

namespace Spirewise;

public static class BlitzStart
{
	private sealed class Tracker
	{
		[CompilerGenerated]
		private sealed class _003CSets_003Ed__20 : IEnumerable<string[]>, IEnumerable, IEnumerator<string[]>, IEnumerator, IDisposable
		{
			private int _003C_003E1__state;

			private string[] _003C_003E2__current;

			private int _003C_003El__initialThreadId;

			private IReadOnlyList<string> o;

			public IReadOnlyList<string> _003C_003E3__o;

			private int _003Ci_003E5__2;

			private int _003Cj_003E5__3;

			private int _003Ck_003E5__4;

			string[] IEnumerator<string[]>.Current
			{
				[DebuggerHidden]
				get
				{
					return _003C_003E2__current;
				}
			}

			object IEnumerator.Current
			{
				[DebuggerHidden]
				get
				{
					return _003C_003E2__current;
				}
			}

			[DebuggerHidden]
			public _003CSets_003Ed__20(int _003C_003E1__state)
			{
				this._003C_003E1__state = _003C_003E1__state;
				_003C_003El__initialThreadId = System.Environment.CurrentManagedThreadId;
			}

			[DebuggerHidden]
			void IDisposable.Dispose()
			{
				_003C_003E1__state = -2;
			}

			private bool MoveNext()
			{
				int num = _003C_003E1__state;
				if (num != 0)
				{
					if (num != 1)
					{
						return false;
					}
					_003C_003E1__state = -1;
					_003Ck_003E5__4++;
					goto IL_00b1;
				}
				_003C_003E1__state = -1;
				_003Ci_003E5__2 = 0;
				goto IL_00fa;
				IL_00fa:
				if (_003Ci_003E5__2 < o.Count)
				{
					_003Cj_003E5__3 = _003Ci_003E5__2 + 1;
					goto IL_00d4;
				}
				return false;
				IL_00b1:
				if (_003Ck_003E5__4 < o.Count)
				{
					_003C_003E2__current = new string[3]
					{
						o[_003Ci_003E5__2],
						o[_003Cj_003E5__3],
						o[_003Ck_003E5__4]
					};
					_003C_003E1__state = 1;
					return true;
				}
				_003Cj_003E5__3++;
				goto IL_00d4;
				IL_00d4:
				if (_003Cj_003E5__3 < o.Count)
				{
					_003Ck_003E5__4 = _003Cj_003E5__3 + 1;
					goto IL_00b1;
				}
				_003Ci_003E5__2++;
				goto IL_00fa;
			}

			bool IEnumerator.MoveNext()
			{
				//ILSpy generated this explicit interface implementation from .override directive in MoveNext
				return this.MoveNext();
			}

			[DebuggerHidden]
			void IEnumerator.Reset()
			{
				throw new NotSupportedException();
			}

			[DebuggerHidden]
			IEnumerator<string[]> IEnumerable<string[]>.GetEnumerator()
			{
				_003CSets_003Ed__20 _003CSets_003Ed__;
				if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == System.Environment.CurrentManagedThreadId)
				{
					_003C_003E1__state = 0;
					_003CSets_003Ed__ = this;
				}
				else
				{
					_003CSets_003Ed__ = new _003CSets_003Ed__20(0);
				}
				_003CSets_003Ed__.o = _003C_003E3__o;
				return _003CSets_003Ed__;
			}

			[DebuggerHidden]
			IEnumerator IEnumerable.GetEnumerator()
			{
				return ((IEnumerable<string[]>)this).GetEnumerator();
			}
		}

		private readonly Control _screen;

		private readonly BlitzStartData _data;

		private readonly BlitzStartChar _ch;

		private readonly double _base;

		private readonly string _key;

		private SceneTree? _tree;

		private int _errors;

		private int _hover = -1;

		private string _shownFor = "";

		private List<string> _offer = new List<string>();

		private double _avgSet;

		private double _avgB;

		private List<(string[] cards, double p)> _top = new List<(string[], double)>();

		private readonly Dictionary<string, string> _names = new Dictionary<string, string>();

		private readonly HashSet<NGridCardHolder> _cleanup = new HashSet<NGridCardHolder>();

		private int _hoverShown = -2;

		private readonly List<StyleBoxFlat> _rowStyles = new List<StyleBoxFlat>();

		public Tracker(Control screen, BlitzStartData data, BlitzStartChar ch, double baseEta, string key)
		{
			_screen = screen;
			_data = data;
			_ch = ch;
			_base = baseEta;
			_key = key;
		}

		public void Begin()
		{
			_tree = _screen.GetTree();
			_tree.ProcessFrame += Tick;
		}

		private void Stop()
		{
			if (_tree != null)
			{
				_tree.ProcessFrame -= Tick;
			}
			_tree = null;
		}

		private double B(string id)
		{
			if (!PatchChanges.IsChangedIn(id, "blitz_start.json.gz"))
			{
				return _ch.b.GetValueOrDefault(id);
			}
			return 0.0;
		}

		private double Eta(string[] s)
		{
			double num = 0.0;
			foreach (string id in s)
			{
				num += B(id);
			}
			for (int j = 0; j < s.Length; j++)
			{
				for (int k = j + 1; k < s.Length; k++)
				{
					if (!PatchChanges.IsChangedIn(s[j], "blitz_start.json.gz") && !PatchChanges.IsChangedIn(s[k], "blitz_start.json.gz"))
					{
						string text2;
						string text3;
						if (string.CompareOrdinal(s[j], s[k]) >= 0)
						{
							string obj = s[k];
							string text = s[j];
							text2 = text;
							text3 = obj;
						}
						else
						{
							string obj2 = s[j];
							string text = s[k];
							text2 = text;
							text3 = obj2;
						}
						num += _ch.pairs.GetValueOrDefault(text3 + "|" + text2);
					}
				}
			}
			return _data.calib * num;
		}

		[IteratorStateMachine(typeof(_003CSets_003Ed__20))]
		private static IEnumerable<string[]> Sets(IReadOnlyList<string> o)
		{
			//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
			return new _003CSets_003Ed__20(-2)
			{
				_003C_003E3__o = o
			};
		}

		private void Tick()
		{
			try
			{
				if (!GodotObject.IsInstanceValid(_screen) || !_screen.IsInsideTree())
				{
					Stop();
				}
				else
				{
					if (!(AccessTools.Field(typeof(NCardGridSelectionScreen), "_grid")?.GetValue(_screen) is NCardGrid nCardGrid))
					{
						return;
					}
					List<NGridCardHolder> list = nCardGrid.CurrentlyDisplayedCardHolders.Where((NGridCardHolder h) => h.CardModel != null).ToList();
					if (list.Count < 4)
					{
						return;
					}
					if (_offer.Count == 0)
					{
						_offer = list.Select((NGridCardHolder h) => h.CardModel.Id.ToString()).ToList();
						foreach (NGridCardHolder item in list)
						{
							_names[item.CardModel.Id.ToString()] = item.CardModel.Title;
						}
						List<double> source = (from s in Sets(_offer)
							select Sig(_base + Eta(s))).ToList();
						_avgSet = source.Average();
						_avgB = ((IEnumerable<string>)_offer).Average((Func<string, double>)B);
						Plugin.Log($"Blitz start ({_key}): offer {string.Join(", ", _offer.Select((string c) => c.Substring(5, c.Length - 5)))}; {_offer.Count((string c) => !_ch.b.ContainsKey(c))} without data");
					}
					HashSet<string> selected = (AccessTools.Field(_screen.GetType(), "_selectedCards")?.GetValue(_screen) as IEnumerable<CardModel>)?.Select((CardModel c) => c.Id.ToString()).ToHashSet() ?? new HashSet<string>();
					string text = string.Join(",", selected.OrderBy((string x) => x)) + "|" + Settings.Current.Enabled;
					if (text == _shownFor)
					{
						if (_hover != _hoverShown)
						{
							ApplyHover(list);
						}
						return;
					}
					_shownFor = text;
					if (!Settings.Current.Enabled)
					{
						Clear(list);
						return;
					}
					_top = (from s in Sets(_offer)
						where selected.All(((IEnumerable<string>)s).Contains<string>)
						select (s: s, Sig(_base + Eta(s))) into t
						orderby t.Item2 descending
						select t).Take(3).ToList();
					double num = Sig(_base);
					foreach (NGridCardHolder item2 in list)
					{
						string id = item2.CardModel.Id.ToString();
						List<int> list2 = (from i in Enumerable.Range(0, _top.Count)
							where _top[i].cards.Contains(id)
							select i).ToList();
						bool highlight = list2.Contains(0);
						if (PatchChanges.IsChangedIn(id, "blitz_start.json.gz"))
						{
							Badges.Attach(item2, PatchChanges.LabelFor(id), Badges.Muted, highlight: false, 150f, 20, 200f, _screen, id);
						}
						else if (_ch.b.ContainsKey(id))
						{
							double x2 = (B(id) - _avgB) * _data.calib * num * (1.0 - num);
							Badges.Attach(item2, Loc.F("{0} vs avg card", Badges.Pct(x2)), Badges.Tone(x2), highlight, 150f, 21, 200f, _screen, id);
						}
						else
						{
							Badges.Attach(item2, Loc.T("no data"), Badges.Muted, highlight: false, 150f, 20, 200f, _screen, id);
						}
						SetPips(item2, list2);
					}
					BuildPanel(selected.Count, list);
					_hover = -1;
					ApplyHover(list);
				}
			}
			catch (Exception ex)
			{
				if (++_errors == 1)
				{
					Plugin.LogError("Blitz start labels: " + ex.GetType().Name + ": " + ex.Message);
				}
				if (_errors > 30)
				{
					Stop();
				}
			}
		}

		private void ApplyHover(List<NGridCardHolder> holders)
		{
			_hoverShown = _hover;
			bool flag = _hover >= 0 && _hover < _top.Count;
			foreach (NGridCardHolder holder in holders)
			{
				string text = holder.CardModel?.Id.ToString();
				holder.Modulate = ((flag && text != null && !_top[_hover].cards.Contains(text)) ? new Color(1f, 1f, 1f, 0.35f) : Colors.White);
			}
			for (int i = 0; i < _rowStyles.Count; i++)
			{
				_rowStyles[i].BgColor = ((i == _hover) ? new Color(1f, 1f, 1f, 0.1f) : new Color(0f, 0f, 0f, 0f));
			}
		}

		private void Clear(List<NGridCardHolder> holders)
		{
			foreach (NGridCardHolder holder in holders)
			{
				Badges.Remove(holder);
				Badges.Remove(holder, "SpireWise_Medals");
				holder.Modulate = Colors.White;
			}
			Badges.Remove(_screen, "SpireWise_BlitzSets");
		}

		private void SetPips(NGridCardHolder h, List<int> medals)
		{
			NGridCardHolder h2 = h;
			Badges.Remove(h2, "SpireWise_Medals");
			if (medals.Count == 0)
			{
				return;
			}
			HBoxContainer hBoxContainer = new HBoxContainer
			{
				Name = "SpireWise_Medals",
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			hBoxContainer.AddThemeConstantOverride("separation", 6);
			foreach (int medal in medals)
			{
				hBoxContainer.AddChild(Pip(Medal[medal], 22f), forceReadableName: false, Node.InternalMode.Disabled);
			}
			h2.AddChild(hBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
			hBoxContainer.Position = new Vector2(-medals.Count * 14, 192f);
			if (!_cleanup.Add(h2))
			{
				return;
			}
			_screen.TreeExiting += delegate
			{
				if (GodotObject.IsInstanceValid(h2))
				{
					Badges.Remove(h2, "SpireWise_Medals");
					h2.Modulate = Colors.White;
				}
			};
		}

		private static Control Pip(Color c, float size)
		{
			Panel obj = new Panel
			{
				CustomMinimumSize = new Vector2(size, size),
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			StyleBoxFlat styleBoxFlat = new StyleBoxFlat
			{
				BgColor = c,
				BorderColor = Colors.Black
			};
			styleBoxFlat.SetCornerRadiusAll((int)(size / 2f));
			styleBoxFlat.SetBorderWidthAll(2);
			obj.AddThemeStyleboxOverride("panel", styleBoxFlat);
			return obj;
		}

		private static Label Text(string s, int size, Color c)
		{
			Label label = new Label();
			label.Text = s;
			label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			label.MouseFilter = Control.MouseFilterEnum.Ignore;
			label.AddThemeFontSizeOverride("font_size", size);
			Loc.Font(label);
			label.AddThemeColorOverride("font_color", c);
			label.AddThemeConstantOverride("outline_size", 5);
			label.AddThemeColorOverride("font_outline_color", Colors.Black);
			return label;
		}

		private void BuildPanel(int selectedCount, List<NGridCardHolder> holders)
		{
			Badges.Remove(_screen, "SpireWise_BlitzSets");
			_rowStyles.Clear();
			Vector2 size = _screen.GetViewportRect().Size;
			List<float> list = (from x in holders.Select((NGridCardHolder h) => h.GlobalPosition.X).Distinct()
				orderby x
				select x).ToList();
			float num = ((list.Count > 1) ? (from d in list.Zip(list.Skip(1), (float a, float b) => b - a)
				where d > 20f
				select d).DefaultIfEmpty(size.X * 0.12f).Min() : (size.X * 0.12f));
			float num2 = ((list.Count > 0) ? (list.Max() + num * 0.5f + size.X * 0.012f) : (size.X * 0.835f));
			float val = ((holders.Count > 0) ? (holders.Min((NGridCardHolder h) => h.GlobalPosition.Y) - num * 0.55f) : (size.Y * 0.26f));
			float num3 = Math.Min(size.X * 0.17f, size.X - num2 - size.X * 0.01f);
			if (num3 < size.X * 0.11f)
			{
				num3 = size.X * 0.15f;
				num2 = size.X - num3 - size.X * 0.01f;
			}
			PanelContainer panelContainer = new PanelContainer
			{
				Name = "SpireWise_BlitzSets",
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			StyleBoxFlat styleBoxFlat = new StyleBoxFlat
			{
				BgColor = new Color(0.08f, 0.09f, 0.11f, 0.9f),
				BorderColor = new Color(0.3f, 0.32f, 0.38f)
			};
			styleBoxFlat.SetBorderWidthAll(1);
			styleBoxFlat.SetCornerRadiusAll(10);
			float contentMarginLeft = (styleBoxFlat.ContentMarginRight = 12f);
			styleBoxFlat.ContentMarginLeft = contentMarginLeft;
			contentMarginLeft = (styleBoxFlat.ContentMarginBottom = 10f);
			styleBoxFlat.ContentMarginTop = contentMarginLeft;
			panelContainer.AddThemeStyleboxOverride("panel", styleBoxFlat);
			VBoxContainer vBoxContainer = new VBoxContainer
			{
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			vBoxContainer.AddThemeConstantOverride("separation", 10);
			panelContainer.AddChild(vBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
			bool flag = _top.Count == 3 && _top[0].p - _top[2].p < _data.even_gap;
			string en = ((selectedCount >= 3) ? "Your set" : ((selectedCount > 0) ? "Best sets with your picks" : "Best sets of 3"));
			vBoxContainer.AddChild(Text("SpireWise · " + Loc.T(en), 18, Badges.Muted), forceReadableName: false, Node.InternalMode.Disabled);
			for (int i = 0; i < _top.Count; i++)
			{
				(string[] cards, double p) tuple = _top[i];
				string[] item = tuple.cards;
				double item2 = tuple.p;
				int idx = i;
				PanelContainer panelContainer2 = new PanelContainer
				{
					MouseFilter = Control.MouseFilterEnum.Stop
				};
				StyleBoxFlat styleBoxFlat2 = new StyleBoxFlat
				{
					BgColor = new Color(0f, 0f, 0f, 0f)
				};
				styleBoxFlat2.SetCornerRadiusAll(6);
				contentMarginLeft = (styleBoxFlat2.ContentMarginRight = 4f);
				styleBoxFlat2.ContentMarginLeft = contentMarginLeft;
				_rowStyles.Add(styleBoxFlat2);
				panelContainer2.AddThemeStyleboxOverride("panel", styleBoxFlat2);
				HBoxContainer hBoxContainer = new HBoxContainer
				{
					MouseFilter = Control.MouseFilterEnum.Ignore
				};
				hBoxContainer.AddThemeConstantOverride("separation", 8);
				CenterContainer centerContainer = new CenterContainer
				{
					MouseFilter = Control.MouseFilterEnum.Ignore
				};
				centerContainer.AddChild(Pip(Medal[i], 18f), forceReadableName: false, Node.InternalMode.Disabled);
				hBoxContainer.AddChild(centerContainer, forceReadableName: false, Node.InternalMode.Disabled);
				VBoxContainer vBoxContainer2 = new VBoxContainer
				{
					MouseFilter = Control.MouseFilterEnum.Ignore,
					SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
				};
				vBoxContainer2.AddChild(Text(string.Join(" + ", item.Select((string c) => _names.GetValueOrDefault(c, c.Substring(5, c.Length - 5)))), 17, Colors.White), forceReadableName: false, Node.InternalMode.Disabled);
				double x2 = item2 - _avgSet;
				vBoxContainer2.AddChild(Text(Loc.F("{0} win chance vs an average set", Badges.Pct(x2)), 15, Badges.Tone(x2)), forceReadableName: false, Node.InternalMode.Disabled);
				hBoxContainer.AddChild(vBoxContainer2, forceReadableName: false, Node.InternalMode.Disabled);
				panelContainer2.AddChild(hBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
				panelContainer2.MouseEntered += delegate
				{
					_hover = idx;
				};
				panelContainer2.MouseExited += delegate
				{
					if (_hover == idx)
					{
						_hover = -1;
					}
				};
				vBoxContainer.AddChild(panelContainer2, forceReadableName: false, Node.InternalMode.Disabled);
			}
			if (flag)
			{
				vBoxContainer.AddChild(Text(Loc.T("These three are about even: pick what you like."), 15, Badges.Gold), forceReadableName: false, Node.InternalMode.Disabled);
			}
			vBoxContainer.AddChild(Text(Loc.T("Hover a set to see its cards. Based on Blitz runs plus standard-mode card data; skill also plays a part."), 13, Badges.Muted), forceReadableName: false, Node.InternalMode.Disabled);
			panelContainer.CustomMinimumSize = new Vector2(num3, 0f);
			_screen.AddChild(panelContainer, forceReadableName: false, Node.InternalMode.Disabled);
			panelContainer.GlobalPosition = new Vector2(num2, Math.Max(val, size.Y * 0.12f));
			panelContainer.Visible = Settings.Current.Enabled;
			panelContainer.CallDeferred(Control.MethodName.ResetSize);
		}
	}

	private static BlitzStartData? _data;

	private static bool _loaded;

	private const string PanelName = "SpireWise_BlitzSets";

	private const string PipsName = "SpireWise_Medals";

	private static readonly Color Silver = new Color(0.78f, 0.8f, 0.84f);

	private static readonly Color Bronze = new Color(0.8f, 0.52f, 0.3f);

	private static readonly Color[] Medal = new Color[3]
	{
		Badges.Gold,
		Silver,
		Bronze
	};

	private static BlitzStartData? Data(string version)
	{
		if (_loaded)
		{
			return _data;
		}
		_loaded = true;
		try
		{
			string text = ModelStore.FindResource(version, "blitz_start.json.gz");
			if (text == null)
			{
				Plugin.Log("no Blitz start-pick data in this build");
				return null;
			}
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(text);
			using GZipStream utf8Json = new GZipStream(stream, CompressionMode.Decompress);
			_data = JsonSerializer.Deserialize<BlitzStartData>(utf8Json);
		}
		catch (Exception ex)
		{
			Plugin.LogError("Blitz start data: " + ex.GetType().Name + ": " + ex.Message);
		}
		return _data;
	}

	public static void ReadyPostfix(object __instance)
	{
		try
		{
			if (!Settings.ShowRewards)
			{
				return;
			}
			RunState runState = RunManager.Instance.DebugOnlyGetState();
			if (runState == null || runState.GetType().GetProperty("GameMode")?.GetValue(runState)?.ToString() != "Blitz" || runState.CurrentActIndex != 0 || runState.TotalFloor > 1)
			{
				return;
			}
			object obj = AccessTools.Field(__instance.GetType(), "_prefs")?.GetValue(__instance);
			if (!((obj?.GetType().GetProperty("MaxSelect")?.GetValue(obj) ?? obj?.GetType().GetField("MaxSelect")?.GetValue(obj)) is int num) || num != 3)
			{
				return;
			}
			Player me = LocalContext.GetMe(runState.Players);
			if (me != null)
			{
				BlitzStartData blitzStartData = Data(ModelStore.PickVersion(ReleaseInfoManager.Instance.ReleaseInfo?.Version));
				string text = RunContext.CharKeyOf(me.Character.Id.ToString());
				if (blitzStartData == null || !blitzStartData.characters.TryGetValue(text, out BlitzStartChar value))
				{
					Plugin.Log("Blitz start: no data for " + text);
					return;
				}
				int index = Math.Clamp(runState.AscensionLevel, 0, value.tier.Count - 1);
				double baseEta = value.a + value.tier[index] + ((runState.Players.Count > 1) ? value.coop : 0.0);
				new Tracker((Control)__instance, blitzStartData, value, baseEta, text).Begin();
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("Blitz start labels failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static double Sig(double x)
	{
		return 1.0 / (1.0 + Math.Exp(0.0 - x));
	}
}
