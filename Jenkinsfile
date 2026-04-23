pipeline {
     agent {
         docker {
             image 'mcr.microsoft.com/dotnet/sdk:10.0'
             label 'in-node1-linux'
             args '-u root:root'    // ← run as root inside container
         }
     }
 
     stages {
 
         stage('Checkout') {
             steps {
                 checkout scm
             }
         }
 
         stage('SonarQube Analysis') {
             steps {
                 withCredentials([string(credentialsId: 'sonar-token',
                                         variable: 'SONAR_TOKEN')]) {
                     sh '''
                         dotnet tool install --global dotnet-sonarscanner
                         export PATH="$PATH:/root/.dotnet/tools"
 
                         dotnet sonarscanner begin \
                           /k:"EPM-ICMP-JAN-2026-DOTNET-TEAM7" \
                           /d:sonar.host.url="https://sonarhyd.epam.com/" \
                           /d:sonar.token="$SONAR_TOKEN"
 
                         dotnet build
 
                         dotnet sonarscanner end \
                           /d:sonar.token="$SONAR_TOKEN"
                     '''
                 }
             }
         }
 
         stage('Quality Gate') {
             steps {
                 timeout(time: 2, unit: 'MINUTES') {
                     waitForQualityGate abortPipeline: true
                 }
             }
         }
 
     }
 }