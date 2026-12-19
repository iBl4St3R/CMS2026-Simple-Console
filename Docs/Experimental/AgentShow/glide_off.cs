// glide_off.cs: wyłącza odtwarzanie GlideRail, chowa panel i tor. Zmienia stan: zatrzymuje film i kasuje nagrania aut w GlideRail.
var BF = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var melon = MelonLoader.MelonMod.RegisteredMelons.First(m => m.Info.Name == "GlideRail");
var sess = (GlideRail.GlideRailSession)melon.GetType().GetField("_session", BF).GetValue(melon); var st = sess.GetType();
if (sess.IsPlaying) { if ((bool)st.GetField("_cinematicMode", BF).GetValue(sess)) st.GetMethod("StopCinematicPlay", BF).Invoke(sess, null); else sess.StopPlayback(); }
var rec = (GlideRail.GlideCarRecorder)st.GetField("_car", BF).GetValue(sess);
foreach (var c in rec.Cars) c.Player.End();
rec.Cars.Clear();
if ((bool)st.GetField("_flyActive", BF).GetValue(sess)) sess.TogglePanel();
var dr = st.GetField("_debugRenderer", BF).GetValue(sess); dr?.GetType().GetMethod("SetVisible").Invoke(dr, new object[] { false });
Result(new { playing = sess.IsPlaying, panel = (bool)st.GetField("_flyActive", BF).GetValue(sess), cars = rec.Cars.Count });
