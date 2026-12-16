using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public List<string> budgetUpgrades = new List<string>();
    public List<string> scannedObjects = new List<string>();
    public string lastCheckpoint;
    public List<string> devlogsGot = new List<string>();
    public List<string> dialogueSeen = new List<string>();
    public bool hasGun;
    public int currLevel;
    public List<string> levelNames = new List<string>();
    public List<float> levelTimes = new List<float>();
    public List<int> levelObjects = new List<int>();
    public List<int> leastLevelObjects = new List<int>();
}
