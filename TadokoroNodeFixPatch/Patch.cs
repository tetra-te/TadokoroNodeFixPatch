using HarmonyLib;
using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using Vortice.Direct2D1;

namespace TadokoroNodeFixPatch
{
    internal static class Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var normalize = typeof(RenderInputNormalizer).GetMethod(nameof(RenderInputNormalizer.Normalize), BindingFlags.Public | BindingFlags.Static);

            var injectIndex = -1;
            var saw入力 = false;

            for (int i = 0; i < codes.Count; i++)
            {
                var code = codes[i];

                if (code.opcode == OpCodes.Ldstr && (code.operand as string) == "入力")
                {
                    saw入力 = true;
                    continue;
                }

                if (saw入力 &&
                    (code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt) &&
                    code.operand is MethodInfo mi &&
                    mi.Name == "GetInput" &&
                    mi.IsGenericMethod &&
                    mi.GetGenericArguments().Length == 1 &&
                    mi.GetGenericArguments()[0] == typeof(object))
                {
                    injectIndex = i;
                    break;
                }
            }

            if (injectIndex < 0 || normalize is null)
            {
                return codes;
            }

            codes.Insert(injectIndex + 1, new CodeInstruction(OpCodes.Call, normalize));
            return codes;
        }
    }

    internal static class RenderInputNormalizer
    {
        private static readonly Type? renderActionType = AccessTools.TypeByName("TadokoroNode.Nodes.RenderAction");

        private static readonly PropertyInfo? actionProperty = renderActionType is null ? null : AccessTools.Property(renderActionType, "Action");

        public static object? Normalize(object? input)
        {
            if (input is null)
            {
                return null;
            }
            if (input is List<Action<ID2D1DeviceContext6>>)
            {
                return input;
            }
            if (input is Action<ID2D1DeviceContext6> single)
            {
                return new List<Action<ID2D1DeviceContext6>> { single };
            }
            if (input is not IEnumerable seq)
            {
                return input;
            }

            var result = new List<Action<ID2D1DeviceContext6>>();

            foreach (var item in seq)
            {
                var action = ToAction(item);
                if (action is not null)
                {
                    result.Add(action);
                }
            }

            return result.Count > 0 ? result : input;
        }

        private static Action<ID2D1DeviceContext6>? ToAction(object? value)
        {
            switch (value)
            {
                case null:
                    return null;
                case Action<ID2D1DeviceContext6> a:
                    return a;
            }

            if (renderActionType is not null && actionProperty is not null && renderActionType.IsInstanceOfType(value))
            {
                return ToAction(actionProperty.GetValue(value));
            }

            if (value is Delegate d)
            {
                return dc => d.DynamicInvoke(dc);
            }

            return null;
        }
    }
}