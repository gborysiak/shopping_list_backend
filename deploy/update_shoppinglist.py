import os
import json
import requests
import urllib3

urllib3.disable_warnings()

def login(url:str, user: str, password: str) : 
    user= {
        "username" : user,
        "password" : password
    }
    #print(user)
    headers = { 
        "Content-Type": "application/json",
        "Accept" : "application/json",
        "User-Agent" : "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36",
        "Accept-Encoding" : "gzip, deflate, br"
    }
    response = requests.post(url=url, json=user, headers=headers, verify=False)

    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        #print(data)
        token = data['token']
        return token
    else:
        print("Erreur :", response.status_code)
        print(response.content)
        exit(1)

staging_api_url = "https://shopping-dev.borysiak.com/api"

# get staging token
url = staging_api_url + "/User/login"
staging_token = login(url, os.environ["STAGING_USER"], os.environ["STAGING_PASSWORD"])

url = staging_api_url + "/ShoppingList/3"
print(url)  
headers = {
    "Authorization" : f"Bearer {staging_token}"    
}
response = requests.get(url=url, headers=headers, verify=False)
# Vérifier si la requête a réussi
if response.status_code == 200:
    data = response.json()  # Convertit la réponse JSON en dictionnaire Python
    print(data)
else:
    print("Erreur :", response.status_code)
    exit(1)

for item in data[0]['shoppingListItem']:
    item['purchased'] = False;
    item['purchaseDate'] = None
    url = staging_api_url + f"/ShoppingList/3/item/{item['id']}"
    response = requests.put(url=url, headers=headers, json=item, verify=False)
    # Vérifier si la requête a réussi
    if response.status_code != 200 :
        print("Erreur :", response.status_code)
        exit(1)
   