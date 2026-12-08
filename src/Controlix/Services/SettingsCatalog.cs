using Controlix.Models;

namespace Controlix.Services;

public static class SettingsCatalog
{
    // Commands are launch targets only. Availability varies by Windows version and edition.
    public static IReadOnlyList<SettingEntry> All { get; } =
    [
        new("display", "Display settings", "System", "Resolution, scaling and multiple displays.", "ms-settings:display", "URI"),
        new("sound", "Sound", "System", "Output, input and sound device settings.", "ms-settings:sound", "URI"),
        new("notifications", "Notifications", "System", "Notification preferences and quiet hours.", "ms-settings:notifications", "URI"),
        new("power", "Power & battery", "System", "Power mode, sleep and battery settings.", "ms-settings:powersleep", "URI"),
        new("storage", "Storage", "System", "Storage usage and cleanup options.", "ms-settings:storagesense", "URI"),
        new("about", "About this PC", "System", "Device specifications and Windows information.", "ms-settings:about", "URI"),
        new("bluetooth", "Bluetooth & devices", "Devices", "Bluetooth, printers and connected devices.", "ms-settings:bluetooth", "URI"),
        new("printers", "Printers & scanners", "Devices", "Manage installed printers and scanners.", "ms-settings:printers", "URI"),
        new("mouse", "Mouse", "Devices", "Mouse buttons, pointer speed and scrolling.", "ms-settings:mousetouchpad", "URI"),
        new("keyboard", "Keyboard", "Devices", "Keyboard preferences.", "ms-settings:typing", "URI"),
        new("network", "Network & Internet", "Network", "Wi-Fi, Ethernet and network status.", "ms-settings:network-status", "URI"),
        new("wifi", "Wi-Fi", "Network", "Available wireless networks and Wi-Fi settings.", "ms-settings:network-wifi", "URI"),
        new("vpn", "VPN", "Network", "VPN connections.", "ms-settings:network-vpn", "URI"),
        new("proxy", "Proxy", "Network", "Proxy configuration.", "ms-settings:network-proxy", "URI"),
        new("apps", "Installed apps", "Apps", "Installed applications and optional features.", "ms-settings:appsfeatures", "URI"),
        new("startup", "Startup apps", "Apps", "Choose which applications start with Windows.", "ms-settings:startupapps", "URI"),
        new("default-apps", "Default apps", "Apps", "Choose default applications and file associations.", "ms-settings:defaultapps", "URI"),
        new("accounts", "Your info", "Accounts", "Account details and sign-in information.", "ms-settings:yourinfo", "URI"),
        new("signin", "Sign-in options", "Accounts", "Windows Hello and sign-in preferences.", "ms-settings:signinoptions", "URI"),
        new("privacy", "Privacy & security", "Privacy", "Privacy controls and application permissions.", "ms-settings:privacy", "URI"),
        new("windows-security", "Windows Security", "Security", "Open the Windows Security application.", "windowsdefender:", "URI"),
        new("control-panel", "Control Panel", "Administration", "Classic Control Panel home.", "control.exe", "Command"),
        new("programs", "Programs and Features", "Administration", "Uninstall or change desktop programs.", "appwiz.cpl", "CPL"),
        new("network-connections", "Network Connections", "Administration", "View and configure network adapters.", "ncpa.cpl", "CPL"),
        new("sound-classic", "Sound (classic)", "Administration", "Classic playback, recording and sound devices dialog.", "mmsys.cpl", "CPL"),
        new("mouse-classic", "Mouse Properties", "Administration", "Classic mouse properties dialog.", "main.cpl", "CPL"),
        new("date-time", "Date and Time", "Administration", "Classic date and time configuration.", "timedate.cpl", "CPL"),
        new("region", "Region", "Administration", "Regional format and location settings.", "intl.cpl", "CPL"),
        new("system-properties", "System Properties", "Administration", "Classic system properties dialog.", "sysdm.cpl", "CPL"),
        new("device-manager", "Device Manager", "Hardware", "View and manage hardware devices and drivers.", "devmgmt.msc", "MSC"),
        new("disk-management", "Disk Management", "Hardware", "Manage disks, partitions and volumes.", "diskmgmt.msc", "MSC"),
        new("services", "Services", "Administration", "View and manage Windows services.", "services.msc", "MSC"),
        new("event-viewer", "Event Viewer", "Administration", "Inspect Windows event logs.", "eventvwr.msc", "MSC"),
        new("task-scheduler", "Task Scheduler", "Administration", "View and manage scheduled tasks.", "taskschd.msc", "MSC"),
        new("computer-management", "Computer Management", "Administration", "Open the Computer Management console.", "compmgmt.msc", "MSC"),
        new("registry-editor", "Registry Editor", "Administration", "Open the Windows Registry Editor.", "regedit.exe", "Command"),
        new("system-information", "System Information", "System", "Detailed hardware and software information.", "msinfo32.exe", "Command"),
        new("resource-monitor", "Resource Monitor", "System", "Detailed CPU, memory, disk and network activity.", "resmon.exe", "Command"),
        new("task-manager", "Task Manager", "System", "Running applications and system performance.", "taskmgr.exe", "Command"),
        new("startup-folder", "Startup folder (current user)", "Files & folders", "Open the current user's Startup folder.", "shell:startup", "Shell"),
        new("common-startup", "Startup folder (all users)", "Files & folders", "Open the all-users Startup folder.", "shell:common startup", "Shell"),
        new("sendto", "Send To folder", "Files & folders", "Open the current user's Send To folder.", "shell:sendto", "Shell"),
        new("fonts", "Fonts folder", "Files & folders", "Browse installed fonts.", "shell:fonts", "Shell")
    ];
}
