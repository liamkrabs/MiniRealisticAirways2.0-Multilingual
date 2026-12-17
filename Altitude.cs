using UnityEngine;

namespace MiniRealisticAirways;

public class Altitude : MonoBehaviour
{
	public static string ToString(AltitudeLevel altitude)
	{
		return altitude switch
		{
			AltitudeLevel.Low => ">", 
			AltitudeLevel.Normal => ">>", 
			AltitudeLevel.High => ">>>", 
			_ => "-", 
		};
	}

	public static bool InputClimb()
	{
		return FlightBindings.Pressed(FlightAction.AltitudeUp);
	}

	public static bool InputDescend()
	{
		return FlightBindings.Pressed(FlightAction.AltitudeDown);
	}
}
