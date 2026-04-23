pipeline {
    agent any

    stages {

        stage('Checkout') {
            steps {
                checkout scm
            }
        }

        stage('Setup Check') {
            steps {
                echo 'Jenkins pipeline is working!'
            }
        }

    }
}