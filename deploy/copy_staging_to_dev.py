import os
import json
import requests

# certificat de développement .NET exporté en PEM (voir README.md) ; utilisé pour localhost seulement
DEV_CA_BUNDLE = os.environ.get("DEV_CA_BUNDLE", True)


def ca(url: str):
    return DEV_CA_BUNDLE if url.startswith("https://localhost") else True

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
    response = requests.post(url=url, json=user, headers=headers, verify=ca(url))

    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        #print(data)
        token = data['token']
        return token
    else:
        print("Erreur :", response.status_code)
        exit(1)


def cleanup_parts(api_url: str, token: str):
    # read parts
    url = api_url + "/Part"
    print(url)  
    headers = {
        "Authorization" : f"Bearer {token}"    
    }
    response = requests.get(url=url, headers=headers, verify=ca(url))
    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        #print(data)
    else:
        print("Erreur :", response.status_code)
        exit(1)

    # delete parts
    for part in data:
        print(part)
        url = api_url + f"/Part/{part['id']}"
        print(url)
        response = requests.delete(url, headers=headers, verify=ca(url))
        if response.status_code != 200:
            print("Erreur pour Part ", part['id'], " : ", response.status_code)
            
def cleanup_category(api_url: str, token: str):
    # read parts
    url = api_url + "/Category"
    print(url)  
    headers = {
        "Authorization" : f"Bearer {token}"    
    }
    response = requests.get(url=url, headers=headers, verify=ca(url))
    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        #print(data)
    else:
        print("Erreur :", response.status_code)
        exit(1)

    # delete parts
    for category in data:
        print(category)
        url = api_url + f"/Category/{category['id']}"
        print(url)
        response = requests.delete(url, headers=headers, verify=ca(url))
        if response.status_code != 200:
            print("Erreur pour Category ", category['id'], " : ", response.status_code)

def cleanup_shoppinglist(api_url: str, token: str):
   # read shopping list
    url = api_url + "/ShoppingList"
    print(url)  
    headers = {
        "Authorization" : f"Bearer {token}"    
    }
    response = requests.get(url=url, headers=headers, verify=ca(url))
    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        #print(data)
    else:
        print("Erreur :", response.status_code)
        exit(1)

    
    for sl in data:
        print(sl)
        # delete shopping list items
        for item in sl['shoppingListItem']:
            print(item)
            url = api_url + f"/ShoppingList/{sl['id']}/Item/{item['id']}"
            print(url)
            response = requests.delete(url, headers=headers, verify=ca(url))
            if response.status_code != 200:
                print("Erreur pour Sl ", sl['id'], " / item ", item['id'],  " : ", response.status_code)
        
        #delete shopping list
        url = api_url + f"/ShoppingList/{sl['id']}"
        print(url)
        response = requests.delete(url, headers=headers, verify=ca(url))
        if response.status_code != 200:
            print("Erreur pour Sl ", sl['id'],  " : ", response.status_code)

def copy_category(staging_token, staging_api_url, dev_token, dev_api_url):
    # read category
    url = staging_api_url + "/Category"
    print(url)  
    headers = {
        "Authorization" : f"Bearer {staging_token}"    
    }
    response = requests.get(url=url, headers=headers, verify=ca(url))
    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        print(data)
    else:
        print("Erreur :", response.status_code)
        exit(1)

    urldev = dev_api_url + "/Category"
    print("url dev : ", urldev)
    headers_dev= {
        "Authorization" : f"Bearer {dev_token}",
        "Content-Type" : "application/json"     
    }
    # write category
    for category in data:
        #print(category)
        #print(type(category))
        response = requests.post(url=urldev, headers=headers_dev, json=category, verify=ca(urldev))
        print(response.status_code, " ", response.content)

def copy_parts(staging_token, staging_api_url, dev_token, dev_api_url):
    # read category
    url = staging_api_url + "/Part"
    print(url)  
    headers = {
        "Authorization" : f"Bearer {staging_token}"    
    }
    response = requests.get(url=url, headers=headers, verify=ca(url))
    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        print(data)
    else:
        print("Erreur :", response.status_code)
        exit(1)

    urldev = dev_api_url + "/Part"
    print("url dev : ", urldev)
    headers_dev= {
        "Authorization" : f"Bearer {dev_token}",
        "Content-Type" : "application/json"     
    }
    # write category
    for part in data:
        #print(category)
        #print(type(category))
        response = requests.post(url=urldev, headers=headers_dev, json=part, verify=ca(urldev))
        print(response.status_code, " ", response.content)

def copy_shoppinglist(staging_token, staging_api_url, dev_token, dev_api_url):
    # read category
    url = staging_api_url + "/ShoppingList"
    print(url)  
    headers = {
        "Authorization" : f"Bearer {staging_token}"    
    }
    response = requests.get(url=url, headers=headers, verify=ca(url))
    # Vérifier si la requête a réussi
    if response.status_code == 200:
        data = response.json()  # Convertit la réponse JSON en dictionnaire Python
        print(data)
    else:
        print("Erreur :", response.status_code)
        exit(1)

    urldev = dev_api_url + "/ShoppingList"
    print("url dev : ", urldev)
    headers_dev= {
        "Authorization" : f"Bearer {dev_token}",
        "Content-Type" : "application/json"     
    }
    # write category
    for sl in data:
        print(sl)
        #print(type(category))
        response = requests.post(url=urldev, headers=headers_dev, json=sl, verify=ca(urldev))
        print(response.status_code, " ", response.content)


dev_api_url =  "https://localhost:7279/api"
staging_api_url = "https://shopping-dev.borysiak.com/api"

# get dev token
url = dev_api_url + "/User/login"
dev_token = login(url, os.environ["DEV_USER"], os.environ["DEV_PASSWORD"])

# cleanup dev data

# remove parts
cleanup_parts( dev_api_url, dev_token)

cleanup_category(dev_api_url, dev_token)

cleanup_shoppinglist(dev_api_url, dev_token)


# get staging token
url = staging_api_url + "/User/login"
staging_token = login(url, os.environ["STAGING_USER"], os.environ["STAGING_PASSWORD"])


copy_category(staging_token, staging_api_url, dev_token, dev_api_url)

copy_parts(staging_token, staging_api_url, dev_token, dev_api_url)

copy_shoppinglist(staging_token, staging_api_url, dev_token, dev_api_url)