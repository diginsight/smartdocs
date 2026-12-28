look at configurations in 
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.devdocs.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.devdocs.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.devec4.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.devec4.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.devlearn.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.devlearn.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.testkz.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.testkz.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.Testmc.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.Testmc.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.TestmcAicm.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.TestmcAicm.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.TestmcDocs.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.TestmcDocs.local.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.TestmcSca.json
C:\dev\darioa\Diginsight\smartdocs.internal\src\Diginsight.SmartDocs.Web\appsettings.TestmcSca.local.json

all speces properties apart from the "Source" specification
        "Source": "Blob",
        "Blob": {
          "AccountUri": "https://develspdaudocsa.blob.core.windows.net",
          "ContainerName": "ekip-ekipconnect4"
        }

should be allowed into the metadata.yml 

please, review all configuration files and 
all the corresponding local folders 

make sure that all the relevant properties are included in the metadata.yml files.
and the configuration files are left with only the "Source" specification and its related settings.
does it make sense? 
this will allow adding spaces dinamically more easily with minimal changes to the configuration files.