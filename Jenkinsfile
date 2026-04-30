pipeline {
    agent any

    environment {
        GIT_REPO = 'https://githyd.epam.com/epm-icmp/jan2026/dotnet/team7/nop_commerce-team-7.git'
        GIT_CREDENTIALS = 'gitlab-new-jenkins-token09'
        BRANCH_NAME = 'develop'
    }

    stages {

        stage('Checkout') {
            steps {
                echo "Checking out branch: ${BRANCH_NAME}"

                git branch: "${BRANCH_NAME}",
                    credentialsId: "${GIT_CREDENTIALS}",
                    url: "${GIT_REPO}"
            }
        }

        stage('Setup Check') {
            steps {
                echo 'Jenkins pipeline is working!'
                sh 'git --version || echo "Git not available on agent"'
            }
        }
    }

    post {
        success {
            echo 'Pipeline completed successfully ✅'
        }

        failure {
            echo 'Pipeline failed ❌ Check Git credentials or repository access'
        }
    }
}