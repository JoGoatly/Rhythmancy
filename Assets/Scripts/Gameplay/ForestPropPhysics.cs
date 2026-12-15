using UnityEngine;

namespace RhythmWitchClone.Gameplay
{
    public static class ForestPropPhysics
    {
        public static void Configure(GameObject prop, string kind, float height, float width)
        {
            if (kind == "Baum" || kind == "Tree")
            {
                var trunk = prop.GetComponent<CapsuleCollider>();
                if (trunk == null) trunk = prop.AddComponent<CapsuleCollider>();
                trunk.isTrigger = false;
                trunk.radius = Mathf.Clamp(width * .12f, .25f, .5f);
                trunk.height = Mathf.Max(2, height * .6f);
                trunk.center = Vector3.up * trunk.height * .5f;
            }
            else if (kind == "Busch01" || kind == "Busch2" || kind == "Bush")
            {
                var area = prop.GetComponent<BoxCollider>();
                if (area == null) area = prop.AddComponent<BoxCollider>();
                area.isTrigger = true;
                area.size = new Vector3(width * .8f, 2, Mathf.Max(.4f, height * .7f));
                area.center = Vector3.up;
                if (prop.GetComponent<BushSlowZone>() == null) prop.AddComponent<BushSlowZone>();
            }
            else if ((kind == "Stein01" || kind == "Stein2" || kind == "NotenStein" || kind == "Rock") && height >= .6f)
            {
                var rock = prop.GetComponent<BoxCollider>();
                if (rock == null) rock = prop.AddComponent<BoxCollider>();
                rock.isTrigger = false;
                // Vertical sides prevent CharacterController stepOffset from climbing the rock.
                rock.size = new Vector3(width * .8f, Mathf.Max(1, height), Mathf.Max(.4f, height * .65f));
                rock.center = Vector3.up * rock.size.y * .5f;
            }
        }
    }
}
