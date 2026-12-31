using UnityEngine;

namespace FlagBandits.Vehicles
{
    /// <summary>Scene marker of a parking spot. The Master Client spawns one buggy here.</summary>
    public class VehicleBay : MonoBehaviour
    {
        [Tooltip("Only big rooms get this buggy (VehicleSettings.thirdBuggyMinTeamSize)")]
        [SerializeField] private bool onlyForBigTeams;

        public bool OnlyForBigTeams => onlyForBigTeams;

        public void Configure(bool bigTeamsOnly)
        {
            onlyForBigTeams = bigTeamsOnly;
        }
    }
}
