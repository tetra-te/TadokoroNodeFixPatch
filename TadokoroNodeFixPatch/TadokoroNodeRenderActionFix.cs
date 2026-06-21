using HarmonyLib;
using System.Reflection;
using YukkuriMovieMaker.Plugin;

namespace TadokoroNodeFixPatch
{
    public class TadokoroNodeRenderActionFix : IPlugin
    {
        public string Name => "タドコロノード修正パッチ by tetra_te";

        private static readonly object sync = new();

        private static bool patched = false;

        public TadokoroNodeRenderActionFix()
        {
            if (patched)
            {
                return;
            }

            lock (sync)
            {
                if (patched)
                {
                    return;
                }
                try
                {
                    var harmony = new Harmony("tetra_te.TadokoroNodeRenderAction.Fix");

                    var target = AccessTools.Method("TadokoroNode.Nodes.YMMStandardEffectNode:Evaluate");

                    var transpiler = typeof(Patch).GetMethod(nameof(Patch.Transpiler), BindingFlags.Public | BindingFlags.Static);

                    if (target is null || transpiler is null)
                    {
                        return;
                    }

                    harmony.Patch(target, transpiler: transpiler);
                    patched = true;
                }
                catch
                {
                }
            }
        }
    }
}
