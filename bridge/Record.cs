// A measuring point on a method of the game: from the moment it is set, every call of that method is
// a line in the log, named 'call Type.Method', with the outcome of an expression as its detail. The
// expression sees the object the method was called on and its arguments. Set it with `do record`,
// which compiles the expression on the session's side.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace YesYourGraceBridge
{
    public static class Record
    {
        private static readonly Harmony harmony = new("YesYourGraceBridge.Record");
        private static readonly Dictionary<MethodBase, Func<object, object[], object>> points = new();

        public static string Start(Type type, string name, Func<object, object[], object> detail)
        {
            List<MethodInfo> methods = AccessTools.GetDeclaredMethods(type).Where(m => m.Name == name).ToList();
            foreach (MethodInfo method in methods)
            {
                bool known = points.ContainsKey(method);
                points[method] = detail;
                if (!known) harmony.Patch(method, postfix: new HarmonyMethod(typeof(Record), nameof(Called)));
            }
            return "recording " + methods.Count + " of " + type.Name + "." + name;
        }

        private static void Called(MethodBase __originalMethod, object __instance, object[] __args)
        {
            string detail;
            try { detail = "" + points[__originalMethod](__instance, __args); }
            catch (Exception trouble) { detail = "expression failed: " + trouble.Message; }  // hers to mend, not the game's to feel
            EventLog.Note("call " + __originalMethod.DeclaringType.Name + "." + __originalMethod.Name, detail);
        }
    }
}
