(function () {
 "use strict";
 const api=(window.KRS_API_BASE_URL||"").replace(/\/$/,""), token=sessionStorage.getItem("krs_access_token");
 const roles=(sessionStorage.getItem("krs_user_roles")||"").split(",").map(x=>x.trim().toLowerCase());
 const allowed=roles.some(x=>["system administrator","training coordinator","administrator"].includes(x));
 const message=document.getElementById("register-message"), body=document.getElementById("learner-register-rows");
 let page=1, pageSize=25, search="";
 function notice(text,type){message.textContent=text;message.className="admin-message "+(type||"");}
 function fmtDate(value){return value?new Date(value).toLocaleDateString("en-ZA"):"—";}
 async function load(){
  if(!token||!allowed){notice("Please sign in with an authorised KRS administrator account.","error");return;}
  if(!api){notice("The KRS API address is not configured.","error");return;}
  notice("Loading learner records…");
  try{
   const params=new URLSearchParams({page:String(page),pageSize:String(pageSize)});
   if(search)params.set("search",search);
   const response=await fetch(api+"/api/learners?"+params.toString(),{headers:{Authorization:"Bearer "+token,Accept:"application/json"},credentials:"omit"});
   if(response.status===401)throw new Error("Your session has expired. Please sign in again.");
   if(response.status===403)throw new Error("Your account is not authorised to view the learner register.");
   if(!response.ok)throw new Error("Could not load learner records (HTTP "+response.status+").");
   const rows=await response.json();body.replaceChildren();
   rows.forEach(x=>{const tr=document.createElement("tr");[x.learnerNumber,x.firstNames+" "+x.surname,x.emailAddress||"—",x.mobileNumber||"—",String(x.status||"").replace(/([a-z])([A-Z])/g,"$1 $2"),fmtDate(x.dateCreatedUtc)].forEach(v=>{const td=document.createElement("td");td.textContent=v;tr.append(td);});body.append(tr);});
   if(!rows.length){const tr=document.createElement("tr"),td=document.createElement("td");td.colSpan=6;td.textContent="No learner records match this search.";td.className="muted";tr.append(td);body.append(tr);}
   document.getElementById("page-indicator").textContent="Page "+page;
   document.getElementById("previous-page").disabled=page===1;
   document.getElementById("next-page").disabled=rows.length<pageSize;
   notice(rows.length+" learner record(s) shown on this page.","success");
  }catch(e){notice(e.message||"Unable to load learner records.","error");}
 }
 document.getElementById("learner-search-form").addEventListener("submit",e=>{e.preventDefault();search=document.getElementById("learner-search").value.trim();page=1;load();});
 document.getElementById("clear-search").addEventListener("click",()=>{document.getElementById("learner-search").value="";search="";page=1;load();});
 document.getElementById("previous-page").addEventListener("click",()=>{if(page>1){page--;load();}});
 document.getElementById("next-page").addEventListener("click",()=>{page++;load();});
 document.getElementById("register-signout").addEventListener("click",()=>["krs_access_token","krs_user_email","krs_user_roles"].forEach(k=>sessionStorage.removeItem(k)));
 load();
})();