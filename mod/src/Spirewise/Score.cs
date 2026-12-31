namespace Spirewise;

public readonly record struct Score(double Gain, double Synergy, bool LowData, bool Known, bool Changed = false);
