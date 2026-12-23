# Borrowing QR handover and return

After a borrowing request is approved, the owner confirms the physical handover. The owner can then select **Show handover QR**. The code contains a protected, five-minute token tied to that borrowing request. The signed-in borrower opens the scan link and the API confirms receipt only if the request is still awaiting that borrower's confirmation. Reusing a code after receipt is rejected. Only the owner can issue a code, and only the borrower can redeem it.

The URL puts the token in the fragment, so the browser does not send it in a normal page request. The borrower checks the item and selects **Confirm receipt**; the scan page then removes the fragment from browser history before posting the token to the API. Do not share screenshots or links containing an active code publicly. The QR adds a convenient in-person confirmation path; the existing manual receipt button remains available.

Local testing: use two verified accounts in separate browsers. The owner approves a borrowing request and confirms handover. Select **Show handover QR**, then **Copy scan link for local testing**. Open the full link in the borrower's browser and select **Confirm receipt**. The request should become active. Open the same link again to verify that replay fails. A `localhost` link copied from a computer will not open on a phone unless the phone can reach the development server over the local network.

For a return, the borrower selects **Start return**, then **Show return QR** and copies the link. The owner opens it in their signed-in browser, checks the returned item, and selects **Confirm return**. The request is completed. The handover and return codes have different protection purposes and cannot be used for the other step.

QR confirmation currently covers borrowing receipt and return. Donation and exchange handovers still use their existing confirmation controls. Production deployment must persist ASP.NET Core Data Protection keys across instances and restarts or unexpired QR codes will stop working.

In Production, set `DataProtection__KeysPath` to an existing absolute directory on persistent storage. Mount the same directory into every API instance and back it up. The API refuses to start when the directory is missing. Restrict access to the API identity because the key files are sensitive. Password recovery tokens also depend on this key ring across restarts.
