properties([
  disableConcurrentBuilds(),
  pipelineTriggers([githubPush()])
])

node {
  try {
    stage('CheckOut'){
      checkout([$class: 'GitSCM', branches: [[name: '*/master']], doGenerateSubmoduleConfigurations: false, extensions: [[$class: 'SubmoduleOption', disableSubmodules: false, parentCredentials: false, recursiveSubmodules: true, reference: '', trackingSubmodules: false]], submoduleCfg: [], userRemoteConfigs: [[url: 'https://github.com/xm-i/HomeDashboardBatch']]])
    }

    stage('Configuration'){
      configFileProvider([configFile(fileId: '709bdcd4-af58-435d-8daf-cdadfc9c0cec', targetLocation: 'HomeDashboardBatch/appsettings.json')]) {}
    }

    stage('Build'){
      dotnetBuild configuration: 'Release', project: 'HomeDashboardBatch.sln', sdk: '.NET10', unstableIfWarnings: true
    }

    withCredentials( \
        bindings: [sshUserPrivateKey( \
          credentialsId: '02c7532f-3df9-4393-bddb-eca365b6fef9', \
          keyFileVariable: 'SSH_KEY')]) {

      stage('Deploy'){
        sh 'scp -pr -i ${SSH_KEY} ./HomeDashboardBatch/bin/Release/net10.0/* root@batch-server.internal:/opt/dashboard-batch'
        sh 'ssh -i ${SSH_KEY} root@batch-server.internal chmod 755 /opt/dashboard-batch'
        sh 'ssh -i ${SSH_KEY} root@batch-server.internal chmod 644 /opt/dashboard-batch/appsettings.json'
      }
    }

    stage('Notify Slack'){
      slackSend(
        color: 'good',
        message: "ダッシュボード(Batch)のデプロイが完了しました。"
      )
    }
  }catch( Exception e ) {
      slackSend(
        color: 'danger',
        message: "ダッシュボード(Batch)のデプロイに失敗しました。"
      )
      throw e
  }
}