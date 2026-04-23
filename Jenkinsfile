 pipeline {
     agent {label 'in-node1-linux'}
 
     stages {
         stage('Checkout') {
             steps { checkout scm }
         }
 
         stage('SonarQube Analysis') {
             steps {
                 withCredentials([string(credentialsId: 'sonar-token',
                                         variable: 'SONAR_TOKEN')]) {
                     bat '''
                         dotnet sonarscanner begin ^
                           /k:"EPM-ICMP-JAN-2026-DOT-TEAM7" ^
                           /d:sonar.host.url="https://sonarhyd.epam.com/" ^
                           /d:sonar.token="%SONAR_TOKEN%"
 
                         dotnet build
 
                         dotnet sonarscanner end ^
                           /d:sonar.token="%SONAR_TOKEN%"
                     '''
                 }
             }
         }
     }
 }