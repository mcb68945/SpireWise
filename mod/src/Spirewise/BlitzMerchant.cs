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
using MegaCrit.Sts2.Core.Runs;

namespace Spirewise;

public static class BlitzMerchant
{
	private sealed class Tracker
	{
		[CompilerGenerated]
		private sealed class _003CCombos_003Ed__12 : IEnumerable<List<int>>, IEnumerable, IEnumerator<List<int>>, IEnumerator, IDisposable
		{
			private int _003C_003E1__state;

			private List<int> _003C_003E2__current;

			private int _003C_003El__initialThreadId;

			private int r;

			public int _003C_003E3__r;

			private List<int> items;

			public List<int> _003C_003E3__items;

			private int _003Ci_003E5__2;

			private IEnumerator<List<int>> _003C_003E7__wrap2;

			List<int> IEnumerator<List<int>>.Current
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
			public _003CCombos_003Ed__12(int _003C_003E1__state)
			{
				this._003C_003E1__state = _003C_003E1__state;
				_003C_003El__initialThreadId = System.Environment.CurrentManagedThreadId;
			}

			[DebuggerHidden]
			void IDisposable.Dispose()
			{
				int num = _003C_003E1__state;
				if (num == -3 || num == 2)
				{
					try
					{
					}
					finally
					{
						_003C_003Em__Finally1();
					}
				}
				_003C_003E7__wrap2 = null;
				_003C_003E1__state = -2;
			}

			private bool MoveNext()
			{
				try
				{
					switch (_003C_003E1__state)
					{
					default:
						return false;
					case 0:
						_003C_003E1__state = -1;
						if (r == 0)
						{
							_003C_003E2__current = new List<int>();
							_003C_003E1__state = 1;
							return true;
						}
						_003Ci_003E5__2 = 0;
						goto IL_0112;
					case 1:
						_003C_003E1__state = -1;
						return false;
					case 2:
						{
							_003C_003E1__state = -3;
							goto IL_00e8;
						}
						IL_00e8:
						if (_003C_003E7__wrap2.MoveNext())
						{
							List<int> current = _003C_003E7__wrap2.Current;
							_003C_003E2__current = new List<int> { items[_003Ci_003E5__2] }.Concat(current).ToList();
							_003C_003E1__state = 2;
							return true;
						}
						_003C_003Em__Finally1();
						_003C_003E7__wrap2 = null;
						_003Ci_003E5__2++;
						goto IL_0112;
						IL_0112:
						if (_003Ci_003E5__2 <= items.Count - r)
						{
							_003C_003E7__wrap2 = Combos(items.Skip(_003Ci_003E5__2 + 1).ToList(), r - 1).GetEnumerator();
							_003C_003E1__state = -3;
							goto IL_00e8;
						}
						return false;
					}
				}
				catch
				{
					//try-fault
					((IDisposable)this).Dispose();
					throw;
				}
			}

			bool IEnumerator.MoveNext()
			{
				//ILSpy generated this explicit interface implementation from .override directive in MoveNext
				return this.MoveNext();
			}

			private void _003C_003Em__Finally1()
			{
				_003C_003E1__state = -1;
				if (_003C_003E7__wrap2 != null)
				{
					_003C_003E7__wrap2.Dispose();
				}
			}

			[DebuggerHidden]
			void IEnumerator.Reset()
			{
				throw new NotSupportedException();
			}

			[DebuggerHidden]
			IEnumerator<List<int>> IEnumerable<List<int>>.GetEnumerator()
			{
				_003CCombos_003Ed__12 _003CCombos_003Ed__;
				if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == System.Environment.CurrentManagedThreadId)
				{
					_003C_003E1__state = 0;
					_003CCombos_003Ed__ = this;
				}
				else
				{
					_003CCombos_003Ed__ = new _003CCombos_003Ed__12(0);
				}
				_003CCombos_003Ed__.items = _003C_003E3__items;
				_003CCombos_003Ed__.r = _003C_003E3__r;
				return _003CCombos_003Ed__;
			}

			[DebuggerHidden]
			IEnumerator IEnumerable.GetEnumerator()
			{
				return ((IEnumerable<List<int>>)this).GetEnumerator();
			}
		}

		private readonly Control _box;

		private readonly ulong _boxId;

		private readonly BlitzMerchantData _d;

		private SceneTree? _tree;

		private string _shown = "";

		private int _errors;

		public Tracker(Control box, BlitzMerchantData d)
		{
			_box = box;
			_boxId = box.GetInstanceId();
			_d = d;
		}

		public void Begin()
		{
			_tree = _box.GetTree();
			_tree.ProcessFrame += Tick;
		}

		private void Stop()
		{
			if (_tree != null)
			{
				_tree.ProcessFrame -= Tick;
			}
			_tree = null;
			Tracked.Remove(_boxId);
		}

		private double BaseEta()
		{
			RunState runState = RunManager.Instance.DebugOnlyGetState();
			if (runState == null)
			{
				return _d.intercept;
			}
			Player me = LocalContext.GetMe(runState.Players);
			double num = _d.intercept + _d.asc * (double)runState.AscensionLevel + _d.act.ElementAtOrDefault(Math.Clamp(runState.CurrentActIndex, 0, 2));
			if (runState.Players.Count > 1)
			{
				num += _d.coop;
			}
			if (me != null)
			{
				num += _d.@char.GetValueOrDefault(RunContext.CharKeyOf(me.Character.Id.ToString()));
				try
				{
					num += _d.hp * (double)me.Creature.CurrentHp / Math.Max(1.0, me.Creature.MaxHp);
				}
				catch
				{
				}
			}
			return num;
		}

		private void Tick()
		{
			try
			{
				if (!GodotObject.IsInstanceValid(_box) || !_box.IsInsideTree())
				{
					Stop();
				}
				else
				{
					if (!_box.IsVisibleInTree())
					{
						return;
					}
					List<(Control, string, bool)> list = new List<(Control, string, bool)>();
					foreach (Node child in _box.GetChildren())
					{
						if (!(child is Control item) || child.GetType().Name != "NBlitzMerchantSlot")
						{
							continue;
						}
						object obj = child.GetType().GetProperty("Entry")?.GetValue(child);
						if (obj != null)
						{
							string text = obj.GetType().GetProperty("MerchantEntryType")?.GetValue(obj)?.ToString();
							string text2 = obj.GetType().GetProperty("Status")?.GetValue(obj)?.ToString();
							if (text != null)
							{
								list.Add((item, Snake(text), text2 != null && text2 != "Available"));
							}
						}
					}
					if (list.Count == 0)
					{
						return;
					}
					int num = list.Count<(Control, string, bool)>(((Control slot, string type, bool used) s) => s.used);
					bool flag = list.Any<(Control, string, bool)>(((Control slot, string type, bool used) s) => s.used && s.type == "two_more_choices");
					int num2 = Math.Max(0, (flag ? 5 : 3) - num);
					string text3 = string.Join(",", list.Select<(Control, string, bool), string>(((Control slot, string type, bool used) s) => s.type + (s.used ? "*" : ""))) + "|" + num2 + "|" + Settings.Current.Enabled;
					if (text3 == _shown)
					{
						return;
					}
					_shown = text3;
					foreach (var item3 in list)
					{
						Badges.Remove(item3.Item1);
						Badges.Remove(item3.Item1, "SpireWise_Medals");
					}
					Badges.Remove(_box, "SpireWise_BlitzShopHead");
					if (!Settings.Current.Enabled || num2 == 0)
					{
						return;
					}
					List<(Control slot, string type, bool used)> avail = list.Where<(Control, string, bool)>(((Control slot, string type, bool used) s) => !s.used).ToList();
					double num3 = Sig(BaseEta());
					double num4 = ((avail.Count > 0) ? avail.Average(((Control slot, string type, bool used) s) => Coef(s.type)) : 0.0);
					int r = Math.Min(num2, avail.Count);
					List<(List<int> ix, double score)> sets = (from ix in Combos(Enumerable.Range(0, avail.Count).ToList(), r)
						select (ix: ix, score: ix.Sum((int i) => Coef(avail[i].type))) into t
						orderby t.score descending
						select t).Take(3).ToList();
					for (int j = 0; j < avail.Count; j++)
					{
						(Control, string, bool) tuple = avail[j];
						Control slot = tuple.Item1;
						string item2 = tuple.Item2;
						double x = (Coef(item2) - num4) * num3 * (1.0 - num3);
						bool flag2 = _d.pick.ContainsKey(item2);
						bool num5 = _d.lo90c.ContainsKey(item2);
						double num6 = (num5 ? _d.lo90c[item2] : _d.lo90.GetValueOrDefault(item2));
						double num7 = (num5 ? _d.hi90c[item2] : _d.hi90.GetValueOrDefault(item2));
						bool flag3 = flag2 && num6 < 0.0 && num7 > 0.0;
						List<int> medals = (from i in Enumerable.Range(0, sets.Count)
							where sets[i].ix.Contains(j)
							select i).ToList();
						PanelContainer badge = (flag2 ? Badges.Attach(slot, Loc.F("{0} vs avg option", Badges.Pct(x)), Badges.Tone(x), medals.Contains(0), 0f, 20, 210f, _box, null, flag3 ? Loc.T("uncertain") : null) : Badges.Attach(slot, Loc.T("no data"), Badges.Muted, highlight: false, 0f, 20, 210f, _box));
						Callable.From(delegate
						{
							Place(slot, badge, medals);
						}).CallDeferred();
					}
					if (sets.Count == 3 && (sets[0].score - sets[2].score) * num3 * (1.0 - num3) < _d.even_gap)
					{
						PanelContainer panelContainer = Badges.Attach(_box, Loc.T("SpireWise: top picks about even, take what you like"), Badges.Gold, highlight: false, -40f, 18, 460f, _box);
						panelContainer.Name = "SpireWise_BlitzShopHead";
						panelContainer.Position = new Vector2(_box.Size.X / 2f - 230f, -48f);
					}
				}
			}
			catch (Exception ex)
			{
				if (++_errors == 1)
				{
					Plugin.LogError("Blitz merchant labels: " + ex.GetType().Name + ": " + ex.Message);
				}
				if (_errors > 30)
				{
					Stop();
				}
			}
			double Coef(string t)
			{
				return _d.pick.GetValueOrDefault(t);
			}
		}

		private void Place(Control slot, Control badge, List<int> medals)
		{
			if (!GodotObject.IsInstanceValid(slot) || !GodotObject.IsInstanceValid(badge))
			{
				return;
			}
			Rect2 rect = ((AccessTools.Field(slot.GetType(), "_icon")?.GetValue(slot) is Control control && GodotObject.IsInstanceValid(control)) ? control.GetGlobalRect() : slot.GetGlobalRect());
			Vector2 size = badge.GetGlobalRect().Size;
			badge.GlobalPosition = new Vector2(rect.GetCenter().X - size.X / 2f, rect.End.Y + 4f);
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
				Panel panel = new Panel
				{
					CustomMinimumSize = new Vector2(20f, 20f),
					MouseFilter = Control.MouseFilterEnum.Ignore
				};
				StyleBoxFlat styleBoxFlat = new StyleBoxFlat
				{
					BgColor = Medal[medal],
					BorderColor = Colors.Black
				};
				styleBoxFlat.SetCornerRadiusAll(10);
				styleBoxFlat.SetBorderWidthAll(2);
				panel.AddThemeStyleboxOverride("panel", styleBoxFlat);
				hBoxContainer.AddChild(panel, forceReadableName: false, Node.InternalMode.Disabled);
			}
			slot.AddChild(hBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
			hBoxContainer.GlobalPosition = new Vector2(rect.GetCenter().X - (float)(medals.Count * 13), rect.End.Y + 4f + size.Y + 4f);
		}

		[IteratorStateMachine(typeof(_003CCombos_003Ed__12))]
		private static IEnumerable<List<int>> Combos(List<int> items, int r)
		{
			//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
			return new _003CCombos_003Ed__12(-2)
			{
				_003C_003E3__items = items,
				_003C_003E3__r = r
			};
		}
	}

	private static BlitzMerchantData? _data;

	private static bool _loaded;

	private static readonly HashSet<ulong> Tracked = new HashSet<ulong>();

	private const string PipsName = "SpireWise_Medals";

	private const string HeadName = "SpireWise_BlitzShopHead";

	private static readonly Color Silver = new Color(0.78f, 0.8f, 0.84f);

	private static readonly Color Bronze = new Color(0.8f, 0.52f, 0.3f);

	private static readonly Color[] Medal = new Color[3]
	{
		Badges.Gold,
		Silver,
		Bronze
	};

	private static BlitzMerchantData? Data(string version)
	{
		if (_loaded)
		{
			return _data;
		}
		_loaded = true;
		try
		{
			string text = ModelStore.FindResource(version, "blitz_merchant.json.gz");
			if (text == null)
			{
				return null;
			}
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(text);
			using GZipStream utf8Json = new GZipStream(stream, CompressionMode.Decompress);
			_data = JsonSerializer.Deserialize<BlitzMerchantData>(utf8Json);
		}
		catch (Exception ex)
		{
			Plugin.LogError("Blitz merchant data: " + ex.GetType().Name + ": " + ex.Message);
		}
		return _data;
	}

	public static void FillSlotPostfix(object __instance)
	{
		try
		{
			Settings.StartHotkey();
			if (Settings.ShowShop && __instance is Control control && control.GetParent() is Control control2 && Tracked.Add(control2.GetInstanceId()))
			{
				BlitzMerchantData blitzMerchantData = Data(ModelStore.PickVersion(ReleaseInfoManager.Instance.ReleaseInfo?.Version));
				if (blitzMerchantData == null)
				{
					Plugin.Log("Blitz merchant: no data in this build");
				}
				else
				{
					new Tracker(control2, blitzMerchantData).Begin();
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("Blitz merchant labels failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static double Sig(double x)
	{
		return 1.0 / (1.0 + Math.Exp(0.0 - x));
	}

	private static string Snake(string s)
	{
		return string.Concat(s.Select(delegate(char ch, int i)
		{
			if (!char.IsUpper(ch))
			{
				return ch.ToString();
			}
			ReadOnlySpan<char> readOnlySpan = ((i > 0) ? "_" : "");
			char reference = char.ToLowerInvariant(ch);
			return string.Concat(readOnlySpan, new ReadOnlySpan<char>(ref reference));
		}));
	}
}
