using Elements.Core;
using FrooxEngine;
using FrooxEngine.UIX;
using HarmonyLib;
using Renderite.Shared;
using ResoniteModLoader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using static OfficialAssets.Graphics.Icons;

namespace ThreeDimensionalDashOnScreen
{
	public class ThreeDimensionalDashOnScreen : ResoniteMod
	{
		public override string Name => "3DDashOnScreenResonite";
		public override string Author => "rampa3";
		public override string Version => "3.6.2";
		public override string Link => "https://github.com/rampa3/3DDashOnScreenResonite";
		private static ModConfiguration Config;


		private static ConditionalWeakTable<InteractiveCameraControl, Grabbable> CameraUIGrabbables = new ConditionalWeakTable<InteractiveCameraControl, Grabbable>();
		private static ConditionalWeakTable<InteractiveCameraControl, Slider> CameraUISliders = new ConditionalWeakTable<InteractiveCameraControl, Slider>();

		[AutoRegisterConfigKey]
		private static ModConfigurationKey<bool> MOD_ENABLED = new ModConfigurationKey<bool>("ModEnabled", "Enabled", () => true);

		[AutoRegisterConfigKey]
		private static ModConfigurationKey<bool> RELEASE_CAM_UI = new ModConfigurationKey<bool>("ReleaseCamUI", "Release Camera Controls UI from its slider", () => false);

		//[AutoRegisterConfigKey]
		//private static ModConfigurationKey<Key> UI_EDIT_MODE_KEY = new ModConfigurationKey<Key>("UIEditModeKey", "UI edit mode key", () => Key.F4);

		public override void OnEngineInit()
		{
			Config = GetConfiguration();
			Config.Save(true);
			Harmony harmony = new Harmony("net.rampa3.3DDashOnScreenResonite");
			patchDash(harmony);
			patchSlotPositioning(harmony);
			Msg("All patches applied successfully for Dash 3d Core Fixes!");
			patchCameraUI(harmony);
            Msg("Patched Camera UI!");
            disableForceItemKeepGrabbed(harmony);
            Msg("Patched grabbed items when opening dash");
            fixResoniteNotifications(harmony);
			Msg("Patched resonite notifications position");
            
            Msg("All patches applied successfully for 3dDashMod!");


		}

		public static MethodInfo originalUpdateOverlayState = AccessTools.DeclaredMethod(typeof(UserspaceRadiantDash), "UpdateOverlayState", new Type[] { });



        private static void disableForceItemKeepGrabbed(Harmony harmony)
		{
			MethodInfo original = AccessTools.DeclaredMethod(typeof(InteractionHandler), "OnInputUpdate", new Type[] { });
			MethodInfo transpiler = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.disableForceItemKeepGrabbedTranspiler));
			harmony.Patch(original, transpiler: new HarmonyMethod(transpiler));
			Debug("Forcing keep last item held when dash is open patched out!");
		}



		private static void fixResoniteNotifications(Harmony harmony)
		{
			MethodInfo original = AccessTools.DeclaredMethod(typeof(NotificationPanel), "OnCommonUpdate");
			MethodInfo postfix = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(notificationPanelPostfix));
			harmony.Patch(original, postfix: new HarmonyMethod(postfix));
			Debug("Notifications fix applied!");
		}

		private static void notificationPanelPostfix(NotificationPanel __instance, SyncRef<Canvas> ____canvas)
		{
			if (Config.GetValue(MOD_ENABLED))
			{
				____canvas.Target.Size.Value = NotificationPanel.CANVAS_SIZE;
				Slot slot = __instance.Slot;
				float3 v = float3.One;
				slot.LocalScale = v * NotificationPanel.VR_SCALE;
				__instance.Slot.LocalPosition = float3.Zero;

			}

		}



		public static bool Check_VRActive_When_Mod_Enabled(InputInterface __instance)
		{
			return Config.GetValue(MOD_ENABLED) || __instance.VR_Active; //return vr active if mod is enabled, else return the actual vr active value
		}

		public static bool Check_ScreenActive_When_Mod_Enabled(InputInterface __instance)
		{
			return !Check_VRActive_When_Mod_Enabled(__instance); //return vr active if mod is enabled, else return the actual vr active value
		}

		private static IEnumerable<CodeInstruction> disableForceItemKeepGrabbedTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			var codes = new List<CodeInstruction>(instructions);
			for (var i = 0; i < codes.Count; i++)
			{
				if (codes[i].opcode == OpCodes.Ldarg_0 && codes[i + 1].opcode == OpCodes.Ldfld && codes[i + 2].opcode == OpCodes.Stloc_0 && codes[i + 3].opcode == OpCodes.Ldarg_0 && codes[i + 4].opcode == OpCodes.Call && codes[i + 5].opcode == OpCodes.Callvirt && ((MethodInfo)codes[i + 5].operand == typeof(InputInterface).GetMethod("get_VR_Active")))
				{
					codes[i + 5] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.Check_VRActive_When_Mod_Enabled))); //change the if statement to return user is in vr always if mod is enabled

				}
			}
			return codes.AsEnumerable();
		}

		private static void patchCameraUI(Harmony harmony)
		{
			MethodInfo original = AccessTools.DeclaredMethod(typeof(InteractiveCameraControl), "OnAttach", new Type[] { });
			MethodInfo OnUpdateCamera = AccessTools.DeclaredMethod(typeof(InteractiveCameraControl), "OnCommonUpdate", new Type[] { });


			MethodInfo transpiler = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(CameraUITranspiler));
			MethodInfo postfix = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(removeCamUISlider));
			MethodInfo postfixupdate = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(removeCamUISliderPostfix));

			harmony.Patch(original, transpiler: new HarmonyMethod(transpiler));
			harmony.Patch(original, postfix: new HarmonyMethod(postfix));
			harmony.Patch(OnUpdateCamera, postfix: new HarmonyMethod(postfixupdate));
			Debug("Camera Controls patched!");
		}

		public static bool CheckModEnabledForCameraUIRelease_TranspilerPatch()
		{
			return Config.GetValue(RELEASE_CAM_UI); //only release camera controls UI if the config is set to true
		}

		public static void removeCamUISliderPostfix(InteractiveCameraControl __instance)
		{
			Slider slider;
			Grabbable grabbable;
			if (Config.GetValue(RELEASE_CAM_UI))
			{
				CameraUISliders.TryGetValue(__instance, out slider);
				slider?.Enabled = false;
				CameraUIGrabbables.TryGetValue(__instance, out grabbable);
				grabbable?.Enabled = true;
			}
			else
			{
				CameraUISliders.TryGetValue(__instance, out slider);
				slider?.Enabled = true;
				CameraUIGrabbables.TryGetValue(__instance, out grabbable);
				grabbable?.Enabled = false;
			}
		}

		private static IEnumerable<CodeInstruction> CameraUITranspiler(IEnumerable<CodeInstruction> instructions)
		{
			var codes = new List<CodeInstruction>(instructions);
			for (var i = 0; i < codes.Count; i++)
			{
				if (!Config.GetValue(RELEASE_CAM_UI) && codes[i].opcode == OpCodes.Ldarg_0 && codes[i + 1].opcode == OpCodes.Call && codes[i + 2].opcode == OpCodes.Callvirt && ((MethodInfo)codes[i + 2].operand == typeof(InputInterface).GetMethod("get_VR_Active")) && codes[i + 3].opcode == OpCodes.Brfalse_S)
				{
					codes[i + 2] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.Check_VRActive_When_Mod_Enabled))); //change the if statement to return user is in vr always if mod is enabled
				}
			}
			return codes.AsEnumerable();
		}

		private static void removeCamUISlider(InteractiveCameraControl __instance)
		{

			Slider slider = __instance.Slot.GetComponent<Slider>(null, false);
			CameraUISliders.Add(__instance, slider);
			CameraUIGrabbables.Add(__instance, __instance.Slot.AttachComponent<Grabbable>());
		}


		private static void patchSlotPositioning(Harmony harmony)
		{
			MethodInfo original = AccessTools.Method(typeof(SlotPositioning), nameof(SlotPositioning.PositionInFrontOfUser));
			MethodInfo transpiler = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(positioningTranspiler));
			harmony.Patch(original, transpiler: new HarmonyMethod(transpiler));
			Msg("Slot positioning patched!");
		}

		private static IEnumerable<CodeInstruction> positioningTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			var codes = new List<CodeInstruction>(instructions);

			for (var i = 0; i < codes.Count; i++)
			{
				if (codes[i].opcode == OpCodes.Callvirt)
				{
					if ((MethodInfo)codes[i].operand == typeof(InputInterface).GetMethod("get_VR_Active"))
					{
						codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.Check_VRActive_When_Mod_Enabled)));
					}
					if ((MethodInfo)codes[i].operand == typeof(InputInterface).GetMethod("get_ScreenActive"))
					{

						codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.Check_ScreenActive_When_Mod_Enabled)));
					}
				}



			}
			return codes;
		}

		private static void patchDash(Harmony harmony)
		{
			MethodInfo originalOnCommonUpdate = AccessTools.DeclaredMethod(typeof(UserspaceRadiantDash), "OnCommonUpdate", new Type[] { });
            MethodInfo originalOnAttach = AccessTools.DeclaredMethod(typeof(UserspaceRadiantDash), "OnAttach", new Type[] { });

            MethodInfo radiantDashCommonUpdateTranspiler = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(RadiantDashCommonUpdateTranspiler));
			MethodInfo onCommonUpdatePostfix = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ScreenProjectionPatch));
            MethodInfo updateOverlayStateTranspile = AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(UpdateOverlayStateTranspile));

            harmony.Patch(originalOnCommonUpdate, transpiler: new HarmonyMethod(radiantDashCommonUpdateTranspiler));
			harmony.Patch(originalOnCommonUpdate, postfix: new HarmonyMethod(onCommonUpdatePostfix));
			harmony.Patch(originalUpdateOverlayState, transpiler: new HarmonyMethod(updateOverlayStateTranspile));
            Debug("Dash patched!");
		}


		public static void GlobalBlockPatch_ScreenActive_TranspileInject(InputInterface __instance)
		{
			if (!Config.GetValue(MOD_ENABLED))
			{
				__instance.RegisterGlobalBlock(KeyboardBlock.GLOBAL_BLOCK);
				__instance.RegisterGlobalBlock(MouseBlock.GLOBAL_BLOCK);
			}
		}

		public static void RegisterCursorUnlock_ScreenActive_TranspileInject(InputBindingManager __instance1, InputInterface __instance2)
		{
			if (!Config.GetValue(MOD_ENABLED))
			{
				__instance1.RegisterCursorUnlock(__instance2 as IWorldElement);
			}
		}

		public static void UnregisterCursorUnlock_ScreenActive_TranspileInject(InputBindingManager __instance1, InputInterface __instance2)
		{
			__instance1.UnregisterCursorUnlock(__instance2 as IWorldElement);
		}

		public static void UpdateOverlayStatePatch(UserspaceRadiantDash __instance)
        {
            MOD_ENABLED.OnChanged += (newval) => __instance.World.RunSynchronously(() => originalUpdateOverlayState.Invoke(__instance, new object[] { }));
        }

		private static IEnumerable<CodeInstruction> RadiantDashCommonUpdateTranspiler(IEnumerable<CodeInstruction> instructions)
		{  //remove blocking of controls when dash is open
			var codes = new List<CodeInstruction>(instructions);

            codes.InsertRange(0, 
				new CodeInstruction[] {
					codes[0], //load arg 0, aka this, onto the stack so we can pass it to our method
					new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.UpdateOverlayStatePatch)))
				}
			);

            for (var i = 0; i < codes.Count; i++)
			{
				if (codes[i].opcode == OpCodes.Ldsfld && (FieldInfo)codes[i].operand == typeof(KeyboardBlock).GetField("GLOBAL_BLOCK"))
				{
					//redirect code to our method that checks if the mod is enabled, and override behavior to not block keyboard and mouse controls if it is enabled
					codes[i].opcode = OpCodes.Nop;
					codes[i + 1] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.GlobalBlockPatch_ScreenActive_TranspileInject)));
					codes[i + 2].opcode = OpCodes.Nop;
					codes[i + 3].opcode = OpCodes.Nop;
					codes[i + 4].opcode = OpCodes.Nop;
					codes[i + 5].opcode = OpCodes.Nop;
				}
				if (codes[i].opcode == OpCodes.Callvirt && ((MethodInfo)codes[i].operand == typeof(InputBindingManager).GetMethod("RegisterCursorUnlock") ||
				(MethodInfo)codes[i].operand == typeof(InputBindingManager).GetMethod("UnregisterCursorUnlock")))
				{
					//redirect code to our method that checks if the mod is enabled and only blocks mouse controls if it is not	
					if ((MethodInfo)codes[i].operand == typeof(InputBindingManager).GetMethod("RegisterCursorUnlock"))
					{
						codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.RegisterCursorUnlock_ScreenActive_TranspileInject)));
					}
					else
					{
						codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.UnregisterCursorUnlock_ScreenActive_TranspileInject)));
					}
				}
			}

			return codes.AsEnumerable();
		}
		private static void ScreenProjectionPatch(UserspaceRadiantDash __instance)
		{
            __instance.Dash.ScreenProjection.Value = ThreeDimensionalDashOnScreen.Check_ScreenActive_When_Mod_Enabled(__instance.InputInterface); //make screenprojection always true if mod is enabled, or just check if in vr.
		}

		//make UI update only run if mod enabled state changes.
        private static IEnumerable<CodeInstruction> UpdateOverlayStateTranspile(IEnumerable<CodeInstruction> instructions)
		{
			var codes = new List<CodeInstruction>(instructions);
			for (var i = 0; i < codes.Count; i++)
			{
				if (codes[i].opcode == OpCodes.Callvirt && ((MethodInfo)codes[i].operand == typeof(InputInterface).GetMethod("get_VR_Active")))
				{
					codes[i] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ThreeDimensionalDashOnScreen), nameof(ThreeDimensionalDashOnScreen.Check_VRActive_When_Mod_Enabled)));
                }
			}
			return codes.AsEnumerable();
		}
	}

	

}
