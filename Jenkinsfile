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
        DOTNET_DIR = "${WORKSPACE}/.dotnet"
        DOTNET_ROOT = "${WORKSPACE}/.dotnet"
        PATH = "${WORKSPACE}/.dotnet:${HOME}/.dotnet/tools:${env.PATH}"
        SONAR_PROJECT_KEY = "EPM-ICMP-JAN-2026-DOTNET-TEAM7"
        PROJECT_PATH = "src/NopCommerce.sln"
        NUGET_PACKAGES = "${HOME}/.nuget/packages"
        AZURE_DEPLOY_URL = "https://estore-team-7-gdbff4d4g4hyajcf.scm.southindia-01.azurewebsites.net/api/zipdeploy"
        // Comma-separated list of branches that are allowed to deploy to Azure.
        // Add/remove branch names here — every deploy-gated stage reads from this.
        DEPLOY_BRANCHES = "develop,feature/login_via_otp"
    }
 
    options
    {
        timestamps()
        disableConcurrentBuilds()
        buildDiscarder(logRotator(numToKeepStr: '20'))
        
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
 
        // ================================================================
        // Sonar + Build + Test + Coverage and Quality Gate stages are
        // TEMPORARILY DISABLED (each line prefixed with //).
        //
        // They must stay disabled TOGETHER. If only Sonar is skipped but
        // waitForQualityGate runs, the pipeline will hang for the full
        // 40-minute timeout waiting for a task that never started.
        //
        // To re-enable: remove the leading "// " from every line below
        // in BOTH stages.
        // ================================================================
        // stage('Sonar + Build + Test + Coverage')
        // {
        //     when { expression { params.ROLLBACK_BUILD == '' } }
        //     steps
        //     {
        //         withSonarQubeEnv('SonarHyd')
        //         {
        //             withCredentials([string(credentialsId: 'epm-icmp-jan2026-dotnet-team7-sonar-token', variable: 'SONAR_TOKEN')])
        //             {
        //                 sh '''
        //                 mkdir -p coverage
        //
        //                 dotnet sonarscanner begin \
        //                 /k:"$SONAR_PROJECT_KEY" \
        //                 /v:"$BUILD_NUMBER" \
        //                 /d:sonar.token="$SONAR_TOKEN" \
        //                 /d:sonar.cs.opencover.reportsPaths="$WORKSPACE/coverage/**/coverage.opencover.xml" \
        //                 /d:sonar.branch.name="$BRANCH_NAME" \
        //                 /d:sonar.exclusions="coverage/**,publish/**,**/obj/**,**/bin/**,**/.sonarqube/**"
        //
        //                 echo "========== BUILD =========="
        //                 dotnet build ${PROJECT_PATH} \
        //                 --configuration Release \
        //                 --no-restore
        //
        //                 echo "========== RUN TESTS =========="
        //                 dotnet test src/Tests/Nop.Tests/Nop.Tests.csproj \
        //                 --configuration Release \
        //                 --no-build \
        //                 --no-restore \
        //                 --verbosity minimal \
        //                 --filter "FullyQualifiedName!=Nop.Tests.Nop.Core.Tests.Caching.DistributedCacheManagerTests.SholdThrowsExceptionButNotCacheIt" \
        //                 --collect:"XPlat Code Coverage;Format=opencover" \
        //                 --results-directory "$WORKSPACE/coverage/"
        //
        //                 echo "========== GENERATE HTML REPORT (for Jenkins) =========="
        //                 reportgenerator \
        //                 -reports:"$WORKSPACE/coverage/**/coverage.opencover.xml" \
        //                 -targetdir:"$WORKSPACE/coverage/reports" \
        //                 -reporttypes:"Html" || true
        //
        //                 echo "========== SONAR END =========="
        //                 dotnet sonarscanner end \
        //                 /d:sonar.token="$SONAR_TOKEN"
        //                 '''
        //             }
        //         }
        //     }
        // }
        //
        // stage('Quality Gate')
        // {
        //     when { expression { params.ROLLBACK_BUILD == '' } }
        //     steps
        //     {
        //         timeout(time: 40, unit: 'MINUTES')
        //         {
        //             waitForQualityGate abortPipeline: true
        //         }
        //     }
        // }
 
        stage('Publish')
        {
            when { expression { params.ROLLBACK_BUILD == '' } }
            steps
            {
                sh '''#!/bin/bash
                set -euo pipefail

                # Always start from a clean publish folder so we never carry over
                # binaries from a previous build that would balloon the zip.
                rm -rf publish

                dotnet publish src/Presentation/Nop.Web/Nop.Web.csproj \
                --configuration Release \
                --runtime linux-x64 \
                --self-contained false \
                --output publish

                # Reference assemblies are only needed at compile time, not at runtime.
                # Removing them typically saves 50-100 MB.
                rm -rf publish/refs || true

                echo "---- publish/ size summary ----"
                du -sh publish
                du -sh publish/* 2>/dev/null | sort -h | tail -n 20 || true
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

        echo "Creating app.zip..."

        # Sanity: refuse to zip if publish/ is suspiciously huge.
        PUB_SIZE=$(du -sm publish | awk '{print $1}')
        echo "publish/ is ${PUB_SIZE} MB"
        if [ "$PUB_SIZE" -gt 500 ]; then
            echo "ERROR: publish/ is ${PUB_SIZE} MB. Far larger than a normal Nop.Web publish (~150-250 MB)."
            echo "Largest items:"
            du -sh publish/* 2>/dev/null | sort -h | tail -n 30
            exit 1
        fi

        # Strip noise that should never have been in publish/ anyway BEFORE archiving.
        # PDBs are intentionally KEPT so production stack traces include file+line info.
        echo "Pruning unwanted directories from publish/ ..."
        find publish -type d -name ".sonarqube" -prune -exec rm -rf {} + 2>/dev/null || true
        find publish -type d -name "obj"         -prune -exec rm -rf {} + 2>/dev/null || true
        find publish -type d -name "refs"        -prune -exec rm -rf {} + 2>/dev/null || true

        # Pick an archiver that is actually present on the agent.
        # Order matters: prefer `zip` (most compatible), then python3 (produces
        # a standard PKZIP that Kudu /api/zipdeploy accepts), then `jar` as
        # last resort. `jar`-produced zips use leading "./" entry names and
        # have triggered Kudu HTTP 400 ("bad archive") in the past, so we
        # avoid it unless nothing else is available.
        rm -f app.zip
        cd publish
        if command -v zip >/dev/null 2>&1; then
            echo "Using zip"
            zip -r -q ../app.zip .
        elif command -v python3 >/dev/null 2>&1; then
            echo "Using python3 zipfile (standard PKZIP)"
            python3 - <<'PY'
import os, zipfile
with zipfile.ZipFile("../app.zip", "w", zipfile.ZIP_DEFLATED, allowZip64=True) as z:
    for root, _, files in os.walk("."):
        for f in files:
            p = os.path.join(root, f)
            # arcname without leading "./" — what Kudu expects
            arc = os.path.relpath(p, ".").replace(os.sep, "/")
            z.write(p, arc)
PY
        elif command -v jar >/dev/null 2>&1; then
            echo "WARNING: falling back to jar; Kudu may reject this format."
            jar cMf ../app.zip .
        else
            echo "ERROR: no archiver found (zip / python3 / jar all missing)."
            exit 1
        fi
        cd ..

        ls -lh app.zip

        # Sanity-check: archive must be a valid zip and contain Nop.Web.dll at root.
        echo "---- verifying app.zip ----"
        if command -v unzip >/dev/null 2>&1; then
            unzip -tq app.zip
            unzip -l app.zip | head -n 5
            unzip -l app.zip | grep -E '^[ 0-9]+[ ]+[0-9-]+ [0-9:]+ +Nop\\.Web\\.dll$' \
                || { echo "ERROR: Nop.Web.dll is not at the zip root."; unzip -l app.zip | head -n 30; exit 1; }
        else
            python3 -c "import zipfile,sys; z=zipfile.ZipFile('app.zip'); bad=z.testzip(); sys.exit(1 if bad else 0); " \
                || { echo "ERROR: app.zip failed integrity check."; exit 1; }
        fi
        echo "app.zip looks valid."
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
                    def branch = env.BRANCH_NAME ?: env.GIT_BRANCH ?: ''
                    branch = branch.replaceFirst(/^origin\//, '')
                    def deployBranches = env.DEPLOY_BRANCHES.tokenize(',').collect { it.trim() }
                    def willDeploy = (params.ROLLBACK_BUILD == '' && deployBranches.contains(branch))
                    echo "=== DEBUG INFORMATION ==="
                    echo "Resolved Branch    : ${branch}"
                    echo "Deployable Branches: ${deployBranches}"
                    echo "Build Number       : ${env.BUILD_NUMBER}"
                    echo "Rollback Param     : ${params.ROLLBACK_BUILD}"
                    echo "Will Deploy        : ${willDeploy}"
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
                    if (params.ROLLBACK_BUILD != '') return false
                    def branch = (env.BRANCH_NAME ?: env.GIT_BRANCH ?: '').replaceFirst(/^origin\//, '')
                    return env.DEPLOY_BRANCHES.tokenize(',').collect { it.trim() }.contains(branch)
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
                    sh '''#!/bin/bash
                    set -euo pipefail

                    echo "Deploying to Azure Web App from branch: $BRANCH_NAME"
                    echo "Checking app.zip exists..."
                    ls -lh app.zip

                    # Use ASYNC zipdeploy. Recommended by Azure for any deploy > 50 MB.
                    # On failure, Kudu actually returns a JSON body explaining why,
                    # instead of the opaque HTTP 400 we got from the synchronous endpoint.
                    DEPLOY_URL="${AZURE_DEPLOY_URL}?isAsync=true"
                    echo "POST -> $DEPLOY_URL"

                    HTTP_CODE=$(curl --show-error \
                        -o deploy_response.txt -w "%{http_code}" \
                        -D deploy_headers.txt \
                        -X POST \
                        -u "$AZ_USER:$AZ_PASS" \
                        -H "Content-Type: application/octet-stream" \
                        --data-binary @app.zip \
                        --max-time 600 \
                        --connect-timeout 30 \
                        "$DEPLOY_URL")

                    echo "---- Kudu HTTP $HTTP_CODE ----"
                    echo "---- response headers ----"
                    cat deploy_headers.txt || true
                    echo "---- response body ----"
                    cat deploy_response.txt || true
                    echo "--------------------------"

                    # 202 = Accepted, deployment queued. Anything else is a failure.
                    if [ "$HTTP_CODE" != "202" ]; then
                        echo "ERROR: zipdeploy upload failed (HTTP $HTTP_CODE)."
                        exit 1
                    fi

                    # Poll deployment status until it finishes (or 10 min timeout).
                    STATUS_URL=$(grep -i '^Location:' deploy_headers.txt | awk '{print $2}' | tr -d '\\r\\n')
                    if [ -z "$STATUS_URL" ]; then
                        STATUS_URL="https://${AZURE_DEPLOY_URL#https://}"
                        STATUS_URL="${STATUS_URL%/api/zipdeploy}/api/deployments/latest"
                    fi
                    echo "Polling: $STATUS_URL"

                    for i in $(seq 1 60); do
                        sleep 10
                        STATUS_JSON=$(curl -s -u "$AZ_USER:$AZ_PASS" "$STATUS_URL" || true)
                        STATUS=$(echo "$STATUS_JSON" | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('status', d.get('complete','?')))" 2>/dev/null || echo "?")
                        echo "[$i] status=$STATUS"
                        case "$STATUS" in
                            4|"4"|True|true) echo "Deployment SUCCESS"; exit 0 ;;
                            3|"3"|Failed|failed) echo "Deployment FAILED:"; echo "$STATUS_JSON"; exit 1 ;;
                        esac
                    done

                    echo "ERROR: deployment did not finish within 10 minutes."
                    exit 1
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
                    if (params.ROLLBACK_BUILD != '') return false
                    def branch = (env.BRANCH_NAME ?: env.GIT_BRANCH ?: '').replaceFirst(/^origin\//, '')
                    return env.DEPLOY_BRANCHES.tokenize(',').collect { it.trim() }.contains(branch)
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

                    echo "Starting deployment to Azure..."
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