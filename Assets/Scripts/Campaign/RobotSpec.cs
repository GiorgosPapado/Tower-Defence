/// <summary>
/// Campaign only: the base numbers of the Medic, Splitter and Siege walker, and the map each first appears on. Plain C#.
/// The Siege walker's attack is <see cref="AttackSpec.Siege"/>. All numbers are starting values for tuning.
/// </summary>
public sealed class RobotSpec
{
    public const string MedicName = "Medic";
    public const string SplitterName = "Splitter";

    public static readonly RobotSpec Medic = new RobotSpec(MedicName, "map2", 140f, 5.5f, 0f, 20);

    public static readonly RobotSpec Splitter = new RobotSpec(SplitterName, "map3", 220f, 5f, 0f, 30);

    public static readonly RobotSpec SiegeWalker = new RobotSpec(AttackSpec.SiegeName, "map4", 450f, 3.5f, 20f, 80);

    /// <summary>Enemy name in the map definition.</summary>
    public string Name { get; private set; }

    /// <summary>MapDefinition id of the first map with this robot in normal play.</summary>
    public string FirstMap { get; private set; }

    public float Health { get; private set; }

    public float Speed { get; private set; }

    public float Armor { get; private set; }

    /// <summary>Kill money.</summary>
    public int Reward { get; private set; }

    private RobotSpec(string name, string firstMap, float health, float speed, float armor, int reward)
    {
        Name = name;
        FirstMap = firstMap;
        Health = health;
        Speed = speed;
        Armor = armor;
        Reward = reward;
    }

    /// <summary>The numbers of an enemy type by its name; null for the types defined only by their map.</summary>
    public static RobotSpec For(string enemy)
    {
        if (enemy == MedicName) return Medic;
        if (enemy == SplitterName) return Splitter;
        return enemy == AttackSpec.SiegeName ? SiegeWalker : null;
    }
}
