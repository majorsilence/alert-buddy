# Packages a tree already staged by stage.sh, so there is no build step here.
# rpmbuild -bb --target <x86_64|aarch64> -D "_stage <dir>" -D "ab_version <v>" alertbuddy.spec
Name:           alertbuddy
Version:        %{ab_version}
Release:        1
Summary:        A friendly alert receiver for a family
License:        MIT
AutoReqProv:    no
# A self-contained .NET app carries its own runtime and native libraries; rpm must not scan them for dependencies.
Requires:       libicu, fontconfig, libX11, libICE, libSM
%global __os_install_post %{nil}
%global debug_package %{nil}

%description
Connects to a self-hosted ntfy server and turns "something needs a look" messages into a small character, a sound and one
instruction: tell a grown-up. It does not replace smoke or heat alarms.

%install
mkdir -p %{buildroot}
cp -a %{_stage}/. %{buildroot}/

%files
/opt/alertbuddy
/usr/bin/alertbuddy
/usr/share/applications/com.majorsilence.alertbuddy.desktop
/usr/share/icons/hicolor/256x256/apps/com.majorsilence.alertbuddy.png
/usr/share/metainfo/com.majorsilence.alertbuddy.metainfo.xml
