pipeline {
    
    agent
    {
        label 'in-node1-linux'
    }
 
    parameters
    {
        string(name: 'ROLLBACK_BUILD', defaultValue: '', description: 'Enter build number to rollback')
        booleanParam(name: 'FORCE_FAIL', defaultValue: false, description: 'Simulate failure')
    }
 
    environment
    {
        DOTNET_DIR    = "${WORKSPACE}/.dotnet"
        DOTNET_ROOT   = "${WORKSPACE}/.dotnet"
        PATH          = "${WORKSPACE}/.dotnet:${HOME}/.dotnet/tools:${env.PATH}"
        SONAR_PROJECT_KEY = "EPM-ICMP-JAN-2026-DOTNET-TEAM7"
        PROJECT_PATH  = "src/NopCommerce.sln"
        NUGET_PACKAGES = "${HOME}/.nuget/packages"
        AZURE_DEPLOY_URL = "https://estore-team-7-gdbff4d4g4hyajcf.scm.southindia-01.azurewebsites.net/api/zipdeploy"
    }
 
    options
    {
        timestamps()
        disableConcurrentBuilds()
        buildDiscarder(logRotator(numToKeepStr: '20'))
        timeout(time: 70, unit: 'MINUTES')
    }
 
    stages
    {
        stage('Checkout')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps { checkout scm }
        }
 
        stage('Install .NET 10')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                sh '''
                if [ ! -d "$DOTNET_DIR" ]; then
                    echo "Installing .NET SDK 10..."
                    curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
                    chmod +x dotnet-install.sh
                    ./dotnet-install.sh --channel 10.0 --quality ga --install-dir $DOTNET_DIR
                fi
                echo "Installed .NET version:"
                dotnet --version
                '''
            }
        }
 
        stage('Install Tools')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                sh '''
                dotnet tool update --global dotnet-sonarscanner || dotnet tool install --global dotnet-sonarscanner
                dotnet tool update --global dotnet-reportgenerator-globaltool || dotnet tool install --global dotnet-reportgenerator-globaltool
                '''
            }
        }
 
        stage('Restore')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                sh 'dotnet restore ${PROJECT_PATH} --packages ${NUGET_PACKAGES}'
            }
        }
 
        stage('Sonar + Build + Test + Coverage')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                withSonarQubeEnv('SonarHyd')
                {
                    withCredentials([string(credentialsId: 'epm-icmp-jan2026-dotnet-team7-sonar-token', variable: 'SONAR_TOKEN')])
                    {
                        sh '''
                        mkdir -p coverage
 
                        dotnet sonarscanner begin \
                            /k:"$SONAR_PROJECT_KEY" \
                            /v:"$BUILD_NUMBER" \
                            /d:sonar.token="$SONAR_TOKEN" \
                            /d:sonar.cs.opencover.reportsPaths="$WORKSPACE/coverage/coverage.opencover.xml" \
                            /d:sonar.branch.name="$BRANCH_NAME" \
                            /d:sonar.exclusions="coverage/**,publish/**,**/obj/**,**/bin/**,**/.sonarqube/**"
 
                        echo "========== BUILD =========="
                        dotnet build ${PROJECT_PATH} --configuration Release --no-restore
 
                        echo "========== RUN TESTS =========="
                        dotnet test src/Tests/Nop.Tests/Nop.Tests.csproj \
                            --configuration Release \
                            --no-build \
                            --no-restore \
                            --verbosity minimal \
                            --filter "FullyQualifiedName!=Nop.Tests.Nop.Core.Tests.Caching.DistributedCacheManagerTests.SholdThrowsExceptionButNotCacheIt" \
                            /p:CollectCoverage=true \
                            /p:CoverletOutput="$WORKSPACE/coverage/" \
                            /p:CoverletOutputFormat=opencover \
                            /p:Exclude="[xunit.*]*"
 
                        echo "========== GENERATE REPORT =========="
                        reportgenerator \
                            -reports:"$WORKSPACE/coverage/coverage.opencover.xml" \
                            -targetdir:"coverage/reports" \
                            -reporttypes:"Html;Cobertura" || true
 
                        echo "========== SONAR END =========="
                        dotnet sonarscanner end \
                            /d:sonar.token="$SONAR_TOKEN"
                        '''
                    }
                }
            }
        }
 
        stage('Quality Gate')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                timeout(time: 40, unit: 'MINUTES')
                {
                    waitForQualityGate abortPipeline: true
                }
            }
        }
 
        stage('Publish')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                // --runtime linux-x64 + --self-contained false:
                // tells dotnet to only emit linux-x64 native assets,
                // skipping win/osx/arm runtimes that bloat the output.
                // Azure App Service on Linux uses linux-x64, so this is safe.
                sh '''
                dotnet publish src/Presentation/Nop.Web/Nop.Web.csproj \
                    --configuration Release \
                    --no-build \
                    --runtime linux-x64 \
                    --self-contained false \
                    --output publish
                '''
            }
        }
 
        stage('Archiving')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                sh '''#!/bin/bash
                set -euo pipefail

                echo "========== PRE-ZIP CLEANUP =========="

                # 1. Remove debug symbols — saves 100-300 MB on large projects
                find publish -name "*.pdb" -delete
                echo "Removed .pdb debug symbol files"

                # 2. Remove XML doc files inside runtimes — not needed at runtime
                find publish -name "*.xml" -path "*/runtimes/*" -delete

                # 3. Remove non-linux-x64 native runtime folders.
                #    dotnet publish with --runtime linux-x64 should already limit these,
                #    but some NuGet packages still bundle extras.
                if [ -d publish/runtimes ]; then
                    for dir in publish/runtimes/*/; do
                        case "$dir" in
                            *linux-x64*) echo "Keeping: $dir" ;;
                            *) echo "Removing: $dir"; rm -rf "$dir" ;;
                        esac
                    done
                fi

                # 4. Remove leftover test assemblies if any leaked into publish
                find publish -name "*.Tests.dll" -delete 2>/dev/null || true

                echo "========== SIZE AFTER CLEANUP =========="
                du -sh publish/

                echo "========== CREATING app.zip =========="
                cd publish
                zip -r ../app.zip . -x "*.log"
                cd ..

                echo "========== FINAL ZIP SIZE =========="
                ls -lh app.zip
                '''
            }
        }
 
        stage('Archive Artifact')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                archiveArtifacts artifacts: 'app.zip', fingerprint: true
            }
        }

        stage('Debug Info')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                script
                {
                    echo "=== DEBUG INFORMATION ==="
                    echo "Current Branch: ${env.BRANCH_NAME}"
                    echo "Build Number: ${env.BUILD_NUMBER}"
                    echo "Rollback Build Param: ${params.ROLLBACK_BUILD}"
                    echo "Will Deploy: ${params.ROLLBACK_BUILD == '' && env.BRANCH_NAME == 'feature/UpdateJenkinsFile'}"
                    echo "========================="
                }
            }
        }

        stage('Simulate Failure')
        {
            when { expression { params.FORCE_FAIL == true && params.ROLLBACK_BUILD == '' } }
            steps
            {
                sh 'exit 1'
            }
        }
 
        stage('Deploy')
        {
            when
            {
                expression 
                { 
                    params.ROLLBACK_BUILD == '' && env.BRANCH_NAME == 'feature/UpdateJenkinsFile'
                }
            }
            steps
            {
                script
                {
                    echo "=== DEPLOYMENT STARTED ==="
                    echo "Branch Name: ${env.BRANCH_NAME}"
                    echo "Build Number: ${env.BUILD_NUMBER}"
                    echo "Azure Deploy URL: ${env.AZURE_DEPLOY_URL}"
                }

                withCredentials([usernamePassword(
                    credentialsId: 'azure-webapp-deploy',
                    usernameVariable: 'AZ_USER',
                    passwordVariable: 'AZ_PASS'
                )])
                {
                    sh '''
                    echo "Deploying to Azure Web App from branch: $BRANCH_NAME"
                    echo "Checking app.zip exists..."
                    ls -lh app.zip

                    echo "Starting deployment to Azure..."
                    curl --show-error --fail-with-body \
                        -X POST \
                        -u "$AZ_USER:$AZ_PASS" \
                        -H "Content-Type: application/octet-stream" \
                        --data-binary @app.zip \
                        --max-time 600 \
                        --connect-timeout 30 \
                        "$AZURE_DEPLOY_URL"

                    echo "Deployment completed successfully"
                    '''
                }
            }
        }

        stage('Mark Successful Deployment')
        {
            when
            {
                expression 
                { 
                    params.ROLLBACK_BUILD == '' && env.BRANCH_NAME == 'feature/UpdateJenkinsFile'
                }
            }
            steps
            {
                echo "Build #${BUILD_NUMBER} deployed successfully to Azure from branch: ${BRANCH_NAME}"
            }
        }
 
        stage('Rollback')
        {
            when { expression { params.ROLLBACK_BUILD != '' } }
            steps
            {
                withCredentials([usernamePassword(
                    credentialsId: 'azure-webapp-deploy',
                    usernameVariable: 'AZ_USER',
                    passwordVariable: 'AZ_PASS'
                )])
                {
                    copyArtifacts(
                        projectName: env.JOB_NAME,
                        selector: specific(params.ROLLBACK_BUILD),
                        filter: 'app.zip',
                        fingerprintArtifacts: true
                    )

                    sh '''
                    echo "Rolling back to build #${ROLLBACK_BUILD}..."
                    ls -lh app.zip

                    echo "Starting rollback deployment to Azure..."
                    curl --show-error --fail-with-body \
                        -X POST \
                        -u "$AZ_USER:$AZ_PASS" \
                        -H "Content-Type: application/octet-stream" \
                        --data-binary @app.zip \
                        --max-time 600 \
                        --connect-timeout 30 \
                        "$AZURE_DEPLOY_URL"

                    echo "Rollback to build #${ROLLBACK_BUILD} completed"
                    '''
                }
            }
        }
    }
 
    post
    {
        success
        {
            publishHTML([
                allowMissing: true,
                alwaysLinkToLastBuild: true,
                keepAll: true,
                reportDir: 'coverage/reports',
                reportFiles: 'index.html',
                reportName: 'Code Coverage Report'
            ])
        }
 
        always
        {
            archiveArtifacts artifacts: 'coverage/**', allowEmptyArchive: true
        }
 
        cleanup
        {
            cleanWs()
        }
    }
}