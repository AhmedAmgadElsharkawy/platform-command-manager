# platform-command-manager
Distributed Microservices Application.

## Prerequisites:
- install `ingress-nginx` ingress controller
    ```
    // use the following for docker desktop deployment
    kubectl apply -f https://raw.githubusercontent.com/kubernetes/ingress-nginx/controller-v1.15.1/deploy/static/provider/cloud/deploy.yaml
    ```
- add the mssql password secret
    ```
    kubectl create secret generic mssql --from-literal=SA_PASSWORD=<your_password>
    ```
- add PlatformSerive configurations of:
    ```
        "CommandService": <command-service-url>
    ```
