// Battery Guard - Copyright (C) 2026 Dion Fabian. Free software under the GNU General Public License v3.0; see LICENSE.
// The charge limit in the laptop's own firmware, on laptops that offer one (experimental).
//
// Windows itself can't stop a battery charging; only the laptop's firmware can. Some makers let
// programs set its charge limit through their documented WMI interfaces:
//   Dell   root\dcim\sysman\biosattributes: PrimaryBattChargeCfg = Custom, CustomChargeStart/Stop
//   ASUS   root\wmi AsusAtkWmi_WMNB: device 0x00120057 (battery charge limit), DSTS to read, DEVS to set
// Nothing here writes to the embedded controller or installs a driver. Everything is checked first
// and every step can fail safely: then Battery Guard just tells the user when to unplug.
using System;
using System.Management;

namespace BatteryGuard
{
    static class ChargeControl
    {
        const string DellNs = @"root\dcim\sysman\biosattributes";
        const uint AsusBatteryLimit = 0x00120057;

        // "Dell", "ASUS" or "" (no firmware charge limit that Battery Guard knows how to set).
        public static string Detect()
        {
            try
            {
                using (var s = new ManagementObjectSearcher(DellNs, "SELECT PossibleValue FROM EnumerationAttribute WHERE AttributeName='PrimaryBattChargeCfg'"))
                    foreach (ManagementObject o in s.Get())
                        using (o)
                        {
                            var values = o["PossibleValue"] as string[];
                            if (values != null && Array.IndexOf(values, "Custom") >= 0) return "Dell";
                        }
            }
            catch { }
            try
            {
                uint status;
                if (AsusCall("DSTS", AsusBatteryLimit, null, out status) && (status & 0x00010000) != 0) return "ASUS"; // "present" bit
            }
            catch { }
            return "";
        }

        // Calls an ASUS ATK WMI method: the device id goes in the parameter named like "Device...",
        // the value (if any) in the other one; the first number that comes back is returned.
        static bool AsusCall(string method, uint device, uint? value, out uint result)
        {
            result = 0;
            using (var c = new ManagementClass(@"root\wmi", "AsusAtkWmi_WMNB", null))
                foreach (ManagementObject o in c.GetInstances())
                    using (o)
                    {
                        ManagementBaseObject input = o.GetMethodParameters(method);
                        foreach (PropertyData p in input.Properties)
                        {
                            if (p.Name.IndexOf("Device", StringComparison.OrdinalIgnoreCase) >= 0) input[p.Name] = device;
                            else if (value.HasValue) input[p.Name] = value.Value;
                        }
                        ManagementBaseObject output = o.InvokeMethod(method, input, null);
                        if (output != null)
                            foreach (PropertyData p in output.Properties)
                                if (p.Value != null && p.Type == CimType.UInt32) { result = Convert.ToUInt32(p.Value); break; }
                        return true;
                    }
            return false;
        }

        // The Dell setting as it was before Battery Guard changed it (to put it back later), or "".
        public static string DellCurrentMode()
        {
            try
            {
                using (var s = new ManagementObjectSearcher(DellNs, "SELECT CurrentValue FROM EnumerationAttribute WHERE AttributeName='PrimaryBattChargeCfg'"))
                    foreach (ManagementObject o in s.Get())
                        using (o)
                        {
                            var v = o["CurrentValue"] as string[];
                            if (v != null && v.Length > 0) return v[0];
                        }
            }
            catch { }
            return "";
        }

        // Sets the firmware to stop charging at pct (50-100). Null when done, else why not.
        public static string Apply(string kind, int pct)
        {
            pct = Math.Max(50, Math.Min(100, pct));
            try
            {
                if (kind == "Dell")
                {
                    if (pct >= 100) return null;
                    string problem = DellSet("CustomChargeStart", Math.Max(50, pct - 5).ToString())
                        ?? DellSet("CustomChargeStop", pct.ToString())
                        ?? DellSet("PrimaryBattChargeCfg", "Custom");
                    return problem;
                }
                if (kind == "ASUS") return AsusSet(pct);
                return "This laptop has no firmware charge limit Battery Guard can set.";
            }
            catch (Exception ex) { return ex.Message; }
        }

        // Back to how the laptop charged before (Dell: its previous mode; ASUS: to 100%).
        public static string Restore(string kind, string dellMode)
        {
            try
            {
                if (kind == "Dell") return DellSet("PrimaryBattChargeCfg", string.IsNullOrEmpty(dellMode) || dellMode == "Custom" ? "Adaptive" : dellMode);
                if (kind == "ASUS") return AsusSet(100);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        static string DellSet(string name, string value)
        {
            using (var c = new ManagementClass(DellNs, "BIOSAttributeInterface", null))
                foreach (ManagementObject o in c.GetInstances())
                    using (o)
                    {
                        ManagementBaseObject input = o.GetMethodParameters("SetAttribute");
                        input["SecType"] = 0u;
                        input["SecHndCount"] = 0u;
                        input["SecHandle"] = new byte[0];
                        input["AttributeName"] = name;
                        input["AttributeValue"] = value;
                        ManagementBaseObject output = o.InvokeMethod("SetAttribute", input, null);
                        uint status = output == null ? 1u : Convert.ToUInt32(output["Status"]);
                        return status == 0 ? null
                            : status == 2 ? "The BIOS has an administrator password, so Battery Guard can't change its charging setting."
                            : "The BIOS refused " + name + " = " + value + " (status " + status + ").";
                    }
            return "This Dell doesn't offer its BIOS settings to programs.";
        }

        static string AsusSet(int pct)
        {
            uint result;
            if (!AsusCall("DEVS", AsusBatteryLimit, (uint)pct, out result)) return "This ASUS doesn't offer its charge limit to programs.";
            return result == 1 || result == 0 ? null : "The ASUS firmware refused the charge limit (result " + result + ").";
        }
    }
}
