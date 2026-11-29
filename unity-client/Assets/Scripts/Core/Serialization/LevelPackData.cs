using System;

// JsonUtility DTOs: [Serializable], public fields, names exactly as in levels.json.
// The schema is defined by python/sortlab/pack.py. Field names are lowerCamel on purpose.
// ReSharper disable InconsistentNaming
namespace SortPuzzle.Core.Serialization
{
    [Serializable]
    public class LevelPackData
    {
        public int version;
        public string generator;
        public int baseSeed;
        public int botTrials;
        public float botCapFactor;
        public ScoreWeightsData scoreWeights;
        public LevelData[] levels;
    }

    [Serializable]
    public class ScoreWeightsData
    {
        public float minMoves;
        public float botFailure;
        public float deadEndRatio;
    }

    [Serializable]
    public class LevelData
    {
        public int id;
        public int seed;
        public int colors;
        public int capacity;
        public int empty;
        public LaneData[] lanes;
        public MoveData[] solution;
        public int optimalMoves;
        public StarsData stars;
        public MetricsData metrics;
        public float difficulty;
        public bool spike;
    }

    [Serializable]
    public class LaneData
    {
        public int[] cars; // bottom -> top
    }

    [Serializable]
    public class MoveData
    {
        public int from; // "from" is only a contextual keyword in C#, valid as a field name
        public int to;
    }

    [Serializable]
    public class StarsData
    {
        public int three;
        public int two;
    }

    [Serializable]
    public class MetricsData
    {
        public int states;
        public float branchingFactor;
        public float deadEndRatio;
        public float stuckRatio;
        public float botWinRate;
        public int botMoveCap;
    }
}
