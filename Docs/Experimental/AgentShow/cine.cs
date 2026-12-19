// cine.cs mode=play|close : GlideRail Cinematic (sesja moda przez refleksję); path z Vars["glide"] po GlideRailPlay. Zmienia stan: odtwarza film GlideRail (kamera, auta, komendy z keyframe'ów).
var melon = MelonLoader.MelonMod.RegisteredMelons.FirstOrDefault(m => m.Info.Name == "GlideRail");
if (melon == null) { Print("GlideRail not loaded"); return; }
var sess = melon.GetType().GetField("_session", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(melon);
var st = sess.GetType(); var bf = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
if (Arg("mode", "play") == "play") { st.GetMethod("StartCinematicPlay", bf).Invoke(sess, new object[] { 0 }); Result("cinematic started"); }
else
{
    var dr = st.GetField("_debugRenderer", bf)?.GetValue(sess);
    if ((bool)(st.GetProperty("IsPlaying", bf)?.GetValue(sess) ?? false)) Print("still playing");
    if ((bool)st.GetField("_flyActive", bf).GetValue(sess)) st.GetMethod("TogglePanel", bf)?.Invoke(sess, null);
    dr?.GetType().GetMethod("SetVisible")?.Invoke(dr, new object[] { false });
    Result("closed, track hidden: " + (dr != null));
}
