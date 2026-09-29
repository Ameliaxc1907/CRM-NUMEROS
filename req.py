import urllib.request
try:
    with urllib.request.urlopen('http://localhost/CRM/test_insert.aspx') as response:
        html = response.read()
        print(html.decode('utf-8'))
except Exception as e:
    print(e)