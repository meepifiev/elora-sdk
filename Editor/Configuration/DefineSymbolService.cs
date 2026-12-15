using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;

namespace Elora.SDK.Editor.Configuration
{
    public class DefineSymbolService
    {
        public const string Prefix = "ELORASDK_";

        public void Apply(string activeSymbol, BuildTarget target = BuildTarget.WebGL)
        {
            NamedBuildTarget named = Named(target);
            List<string> symbols = new List<string>(PlayerSettings.GetScriptingDefineSymbols(named).Split(';'));
            symbols.RemoveAll(symbol => symbol.StartsWith(Prefix) || string.IsNullOrWhiteSpace(symbol));

            if (string.IsNullOrEmpty(activeSymbol) == false)
            {
                symbols.Add(activeSymbol);
            }

            PlayerSettings.SetScriptingDefineSymbols(named, string.Join(";", symbols));
        }

        public string Current(BuildTarget target = BuildTarget.WebGL)
        {
            foreach (string symbol in PlayerSettings.GetScriptingDefineSymbols(Named(target)).Split(';'))
            {
                if (symbol.StartsWith(Prefix))
                {
                    return symbol;
                }
            }

            return "";
        }

        private NamedBuildTarget Named(BuildTarget target)
        {
            return NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target));
        }
    }
}
