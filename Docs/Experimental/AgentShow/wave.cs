// wave.cs secs=6 type=Pearl final=1 : tęczowa fala kolorów przez rząd aut, na końcu kolory finalne. Zmienia stan: lakier aut (poprzednie kolory nie wracają).
var ids = new[] { "car_ferrarif50-deadbob777", "car_mclarenf1-deadbob777", "car_lamborghinicountach", "car_veyron", "car_delorean-deadbob777" };
var cars = ids.Select(i => FindCar(i)).Where(c => c != null).ToArray();
var pt = (Il2Cpp.PaintType)Enum.Parse(typeof(Il2Cpp.PaintType), Arg("type", "Metallic"));
float secs = ArgFloat("secs", 6f);
var finals = new[] { new Color(0.75f, 0.02f, 0.02f), new Color(1f, 0.55f, 0f), new Color(1f, 0.85f, 0f), new Color(0.05f, 0.25f, 0.9f), new Color(0.85f, 0.85f, 0.9f) };
int steps = 0;
System.Collections.IEnumerator Go()
{
    float t0 = Time.time;
    while (Time.time - t0 < secs)
    {
        float t = Time.time - t0;
        for (int i = 0; i < cars.Length; i++) { var col = Color.HSVToRGB(Mathf.Repeat(t * 0.35f + i * 0.12f, 1f), 0.9f, 1f); cars[i].SetColorAndPaintTypeOnAllParts(col, pt, true); }
        steps++;
        yield return new WaitForSeconds(0.08f);
    }
    if (ArgBool("final", true)) for (int i = 0; i < cars.Length; i++) { cars[i].SetColorAndPaintTypeOnAllParts(finals[i % finals.Length], pt, true); cars[i].SetCurrentColor(finals[i % finals.Length]); cars[i].SetCurrentPaintType(pt); }
    Result(new { cars = cars.Length, steps, fps = 1f / Time.smoothDeltaTime });
}
Async(Go());
