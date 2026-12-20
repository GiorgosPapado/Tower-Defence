using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    private void Awake()
    {
        if(instance != null)
        {
            Debug.Log("More Than One BuildManager");
            return;
        }
        instance = this;
    }

    public GameObject standardTurretPrefab;

    public GameObject anotherTurretPrefab;

    public GameObject LaserTurretPrefab;

    private TurretBlueprint turretToBuild;

    /// <summary>Read by the UI to mark the chosen card.</summary>
    public TurretBlueprint Selected { get { return turretToBuild; } }

    public bool CanBuild { get { return turretToBuild != null; } }
    public bool HasMoney { get { return turretToBuild != null && PlayerStats.Money >= turretToBuild.cost; } }

    public void BuildTurretOn(Node node)
    {
        if (turretToBuild == null || node == null || node.turret != null)
            return;

        if(PlayerStats.Money < turretToBuild.cost)
        {
            Debug.Log("Not enough money to build that!");
            return;
        }

        PlayerStats.Money -= turretToBuild.cost;

       GameObject turret = (GameObject)Instantiate(turretToBuild.prefab, node.GetBuildPosition(), Quaternion.identity);
       node.turret = turret;
       GameEvents.RaiseTurretBuilt(turret);
       GameEvents.RaiseMoneyChanged(PlayerStats.Money);

        Debug.Log("Turret built! € Money left:" + PlayerStats.Money);
    }

    public void SelectTurretToBuild(TurretBlueprint turret)
    {
        turretToBuild = turret;
    }

}
