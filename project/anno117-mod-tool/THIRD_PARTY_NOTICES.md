# Drittanbieterhinweise

Der lesende RDA-2.2-Zugriff in RdaArchive.cs basiert auf dem von RDAExplorer erschlossenen Dateiformat und dessen Leseverfahren. Referenz: https://github.com/lysannschlegel/RDAExplorer, Stand fbc1d7be320b7654382504d765cd8fa309931395. Die entsprechenden Verfahren werden unter den folgenden BSD-Bedingungen verwendet. Die Lizenz betrifft diesen Bestandteil; eine Lizenz für das gesamte Projekt ist weiterhin nicht festgelegt.

Copyright (c) 2011, Ruman Gerst
Copyright (c) 2012, D. Schneider
Copyright (c) 2015, Lysann Schlegel
All rights reserved.

Redistribution and use in source and binary forms, with or without modification,
are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this
   list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.
3. Neither the name of the copyright holder nor the names of its contributors
   may be used to endorse or promote products derived from this software without
   specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND
ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED.
IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT,
INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING,
BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF
LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR
OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF
THE POSSIBILITY OF SUCH DAMAGE.


This software is not in any way affiliated with Ubisoft.

Anno 2070, Anno 2205, Ubisoft and the Ubisoft logo are trademarks of Ubisoft
Entertainment in the US and/or other countries.
Anno, Blue Byte and the Blue Byte logo are trademarks of Ubisoft GmbH in the
US and/or other countries.


## Mitgelieferte .NET-Laufzeit

Das Windows-Installationspaket enthält die selbstenthaltene .NET-/WindowsDesktop-Laufzeit 10.0.14. Ihre unveränderten Lizenztexte stammen aus den gleichnamigen Microsoft-NuGet-Runtimepaketen und liegen unter `project/anno117-mod-tool/licenses/`:

- `dotnet-runtime-license.txt`: `Microsoft.NETCore.App.Runtime.win-x64` 10.0.14, `LICENSE.TXT`.
- `dotnet-runtime-notices.txt`: dasselbe Paket, `THIRD-PARTY-NOTICES.TXT`.
- `dotnet-desktop-license.txt`: `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.14, `LICENSE`.

Das MSI installiert diese Datei als `THIRD_PARTY_NOTICES.md` neben der Programmdatei und die Lizenztexte im Unterordner `Lizenzen`. Das WiX-Toolset (`WixToolset.Sdk` und `WixToolset.Util.wixext` 6.0.2, Microsoft Reciprocal License) erstellt das Paket beim Build und wird nicht mitgeliefert. Dies ändert weder die ungeklärte Gesamtprojektlizenz noch die Rechte an Original-Spielinhalten. Bei einer beauftragten Änderung der Runtimeversion müssen die zugehörigen Lizenztexte gemeinsam aktualisiert werden.
