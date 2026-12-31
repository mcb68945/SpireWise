namespace Spirewise.Crystal;

public static class CsValues
{
	public enum Goal
	{
		Balanced,
		Relic,
		RareCard
	}

	public static double[] Default = new double[9] { 100.0, 12.0, 30.0, 15.0, 25.0, 50.0, -40.0, 10.0, 30.0 };

	public static double RelicGoalValue = 300.0;

	public static double[] For(Goal g)
	{
		double[] array = (double[])Default.Clone();
		double num = ((g != Goal.Relic) ? 150.0 : RelicGoalValue);
		array[0] = num;
		if (g == Goal.RareCard)
		{
			array[5] = 200.0;
		}
		return array;
	}
}
