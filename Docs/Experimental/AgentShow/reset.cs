// reset.cs: usuwa auta pokazu (DeleteCar), do powtórki. Zmienia stan: kasuje auta z gry.
var ids = new[] { "car_ferrarif50-deadbob777", "car_mclarenf1-deadbob777", "car_lamborghinicountach", "car_veyron", "car_delorean-deadbob777" };
int n = 0;
foreach (var cl in UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.CarLoader>()) if (cl != null && ids.Contains(cl.CarID) && cl.GetModel() != null) { cl.DeleteCar(Il2Cpp.DeleteCarReason.PlayerInteraction); n++; }
Result(new { deleted = n });
