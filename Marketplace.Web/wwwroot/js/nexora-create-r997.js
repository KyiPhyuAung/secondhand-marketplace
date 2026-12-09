(() => {
'use strict';
const categoryBrands = {

    "Smartphone": [

        "Apple",
        "Samsung",
        "Xiaomi",
        "Redmi",
        "POCO",
        "Google",
        "OPPO",
        "vivo",
        "realme",
        "OnePlus",
        "HONOR",
        "Huawei",
        "Nothing",
        "Motorola",
        "Nokia / HMD",
        "Sony",
        "ASUS",
        "ZTE",
        "nubia",
        "REDMAGIC",
        "Tecno",
        "Infinix",
        "itel",
        "Meizu",
        "Sharp",
        "TCL",
        "Black Shark"

    ],


    "MacBook": [

        "Apple"

    ],


    "Gaming Laptop": [

        "ASUS / ROG",
        "Acer / Predator",
        "Lenovo / Legion",
        "MSI",
        "Dell / Alienware",
        "HP / OMEN",
        "Gigabyte / AORUS",
        "Razer",
        "Samsung",
        "Clevo",
        "XMG",
        "Schenker",
        "Eluktronics",
        "Origin PC",
        "Medion / Erazer",
        "Machenike",
        "Thunderobot",
        "Colorful",
        "Dream Machines",
        "Aftershock"

    ],


    "Thin & Light Laptop": [

        "ASUS",
        "Acer",
        "Lenovo",
        "Dell",
        "HP",
        "Microsoft",
        "LG",
        "Samsung",
        "Huawei",
        "HONOR",
        "MSI",
        "Razer",
        "Framework",
        "Dynabook",
        "Fujitsu",
        "VAIO"

    ],


    "Business Laptop": [

        "Lenovo",
        "Dell",
        "HP",
        "ASUS",
        "Acer",
        "Microsoft",
        "Dynabook",
        "Fujitsu",
        "Panasonic",
        "Samsung",
        "Framework"

    ],


    "Everyday Laptop": [

        "ASUS",
        "Acer",
        "Lenovo",
        "Dell",
        "HP",
        "MSI",
        "Samsung",
        "Huawei",
        "HONOR",
        "Microsoft",
        "Gateway",
        "Chuwi",
        "Avita",
        "Jumper",
        "Teclast"

    ]

};


/* =========================================
   DEVICE SPECIFICATIONS
   ========================================= */

const specifications = {

    "Smartphone": [

        {
            name: "Storage",
            label: "Storage",
            type: "select",
            options: [
                "64 GB",
                "128 GB",
                "256 GB",
                "512 GB",
                "1 TB"
            ]
        },

        {
            name: "Color",
            label: "Color",
            type: "text",
            placeholder: "e.g. Black Titanium"
        },

        {
            name: "Battery Health",
            label: "Battery Health (%)",
            type: "number",
            min: 0,
            max: 100,
            placeholder: "e.g. 92"
        },

        {
            name: "Screen Condition",
            label: "Screen Condition",
            type: "select",
            options: [
                "Excellent / No Damage",
                "Good / No Damage",
                "Minor Scratches",
                "Heavy Scratches",
                "Cracked",
                "Replaced"
            ]
        },

        {
            name: "Back Glass",
            label: "Back Glass",
            type: "select",
            options: [
                "Original / No Damage",
                "Minor Scratches",
                "Cracked",
                "Replaced"
            ]
        },

        {
            name: "Frame Condition",
            label: "Frame Condition",
            type: "select",
            options: [
                "Excellent / No Damage",
                "Good / No Damage",
                "Minor Scratches",
                "Visible Scratches",
                "Dented"
            ]
        },

        {
            name: "Face ID / Fingerprint",
            label: "Face ID / Fingerprint",
            type: "select",
            options: [
                "Working",
                "Not Working",
                "Not Available"
            ]
        },

        {
            name: "Repair History",
            label: "Repair History",
            type: "select",
            options: [
                "No Repair",
                "Screen Replaced",
                "Battery Replaced",
                "Back Glass Replaced",
                "Camera Repaired",
                "Motherboard Repaired",
                "Other Repair"
            ]
        }

    ],


    "MacBook": [

        {
            name: "Chip",
            label: "Chip",
            type: "text",
            placeholder: "e.g. Apple M4 Pro"
        },

        {
            name: "RAM",
            label: "RAM",
            type: "select",
            options: [
                "8 GB",
                "16 GB",
                "18 GB",
                "24 GB",
                "32 GB",
                "36 GB",
                "48 GB",
                "64 GB",
                "96 GB",
                "128 GB"
            ]
        },

        {
            name: "Storage",
            label: "Storage",
            type: "select",
            options: [
                "256 GB",
                "512 GB",
                "1 TB",
                "2 TB",
                "4 TB",
                "8 TB"
            ]
        },

        {
            name: "Screen Size",
            label: "Screen Size",
            type: "select",
            options: [
                "13-inch",
                "14-inch",
                "15-inch",
                "16-inch"
            ]
        },

        {
            name: "Battery Health",
            label: "Battery Health (%)",
            type: "number",
            min: 0,
            max: 100,
            placeholder: "e.g. 95"
        },

        {
            name: "Cycle Count",
            label: "Battery Cycle Count",
            type: "number",
            min: 0,
            placeholder: "e.g. 120"
        },

        {
            name: "Keyboard Condition",
            label: "Keyboard Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Wear",
                "Some Keys Worn",
                "Some Keys Not Working"
            ]
        },

        {
            name: "Display Condition",
            label: "Display Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Scratches",
                "Dead Pixel",
                "Display Issue",
                "Replaced"
            ]
        },

        {
            name: "Repair History",
            label: "Repair History",
            type: "select",
            options: [
                "No Repair",
                "Battery Replaced",
                "Display Replaced",
                "Keyboard Replaced",
                "Logic Board Repaired",
                "Other Repair"
            ]
        }

    ],


    "Gaming Laptop": [

        {
            name: "CPU",
            label: "CPU",
            type: "text",
            placeholder: "e.g. Intel Core i9-14900HX"
        },

        {
            name: "GPU",
            label: "GPU",
            type: "text",
            placeholder: "e.g. NVIDIA RTX 4080 Laptop GPU"
        },

        {
            name: "VRAM",
            label: "GPU VRAM",
            type: "select",
            options: [
                "4 GB",
                "6 GB",
                "8 GB",
                "12 GB",
                "16 GB",
                "24 GB"
            ]
        },

        {
            name: "RAM",
            label: "RAM",
            type: "select",
            options: [
                "8 GB",
                "16 GB",
                "32 GB",
                "64 GB",
                "96 GB",
                "128 GB"
            ]
        },

        {
            name: "Storage",
            label: "Storage",
            type: "select",
            options: [
                "256 GB",
                "512 GB",
                "1 TB",
                "2 TB",
                "4 TB"
            ]
        },

        {
            name: "Display",
            label: "Display",
            type: "text",
            placeholder: "e.g. 16-inch QHD OLED"
        },

        {
            name: "Refresh Rate",
            label: "Refresh Rate",
            type: "select",
            options: [
                "60 Hz",
                "120 Hz",
                "144 Hz",
                "165 Hz",
                "240 Hz",
                "300 Hz",
                "360 Hz"
            ]
        },

        {
            name: "Battery Condition",
            label: "Battery Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Average",
                "Poor",
                "Battery Replaced"
            ]
        },

        {
            name: "Keyboard Condition",
            label: "Keyboard Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Wear",
                "Some Keys Worn",
                "Some Keys Not Working"
            ]
        },

        {
            name: "Repair History",
            label: "Repair History",
            type: "select",
            options: [
                "No Repair",
                "Battery Replaced",
                "Display Replaced",
                "Keyboard Replaced",
                "Motherboard Repaired",
                "GPU Repaired",
                "Other Repair"
            ]
        }

    ],


    "Thin & Light Laptop": [

        {
            name: "CPU",
            label: "CPU",
            type: "text",
            placeholder: "e.g. Intel Core Ultra 7 258V"
        },

        {
            name: "RAM",
            label: "RAM",
            type: "select",
            options: [
                "8 GB",
                "16 GB",
                "24 GB",
                "32 GB",
                "64 GB"
            ]
        },

        {
            name: "Storage",
            label: "Storage",
            type: "select",
            options: [
                "256 GB",
                "512 GB",
                "1 TB",
                "2 TB"
            ]
        },

        {
            name: "Display",
            label: "Display",
            type: "text",
            placeholder: "e.g. 14-inch 3K OLED"
        },

        {
            name: "Refresh Rate",
            label: "Refresh Rate",
            type: "select",
            options: [
                "60 Hz",
                "90 Hz",
                "120 Hz",
                "144 Hz"
            ]
        },

        {
            name: "Graphics",
            label: "Graphics",
            type: "text",
            placeholder: "e.g. Intel Arc Graphics"
        },

        {
            name: "Battery Condition",
            label: "Battery Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Average",
                "Poor",
                "Battery Replaced"
            ]
        },

        {
            name: "Keyboard Condition",
            label: "Keyboard Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Wear",
                "Some Keys Worn",
                "Some Keys Not Working"
            ]
        },

        {
            name: "Body Condition",
            label: "Body Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Scratches",
                "Visible Scratches",
                "Dented"
            ]
        },

        {
            name: "Repair History",
            label: "Repair History",
            type: "select",
            options: [
                "No Repair",
                "Battery Replaced",
                "Display Replaced",
                "Keyboard Replaced",
                "Motherboard Repaired",
                "Other Repair"
            ]
        }

    ],


    "Business Laptop": [

        {
            name: "CPU",
            label: "CPU",
            type: "text",
            placeholder: "e.g. Intel Core Ultra 7 165U"
        },

        {
            name: "RAM",
            label: "RAM",
            type: "select",
            options: [
                "8 GB",
                "16 GB",
                "32 GB",
                "64 GB"
            ]
        },

        {
            name: "Storage",
            label: "Storage",
            type: "select",
            options: [
                "256 GB",
                "512 GB",
                "1 TB",
                "2 TB"
            ]
        },

        {
            name: "Display",
            label: "Display",
            type: "text",
            placeholder: "e.g. 14-inch WUXGA IPS"
        },

        {
            name: "Graphics",
            label: "Graphics",
            type: "text",
            placeholder: "e.g. Intel Graphics"
        },

        {
            name: "Battery Condition",
            label: "Battery Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Average",
                "Poor",
                "Battery Replaced"
            ]
        },

        {
            name: "Keyboard Condition",
            label: "Keyboard Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Wear",
                "Some Keys Worn",
                "Some Keys Not Working"
            ]
        },

        {
            name: "Touchpad Condition",
            label: "Touchpad Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Wear",
                "Not Working Properly"
            ]
        },

        {
            name: "Body Condition",
            label: "Body Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Scratches",
                "Visible Scratches",
                "Dented"
            ]
        },

        {
            name: "Repair History",
            label: "Repair History",
            type: "select",
            options: [
                "No Repair",
                "Battery Replaced",
                "Display Replaced",
                "Keyboard Replaced",
                "Motherboard Repaired",
                "Other Repair"
            ]
        }

    ],


    "Everyday Laptop": [

        {
            name: "CPU",
            label: "CPU",
            type: "text",
            placeholder: "e.g. Intel Core i5-1335U"
        },

        {
            name: "RAM",
            label: "RAM",
            type: "select",
            options: [
                "4 GB",
                "8 GB",
                "16 GB",
                "24 GB",
                "32 GB"
            ]
        },

        {
            name: "Storage",
            label: "Storage",
            type: "select",
            options: [
                "128 GB",
                "256 GB",
                "512 GB",
                "1 TB",
                "2 TB"
            ]
        },

        {
            name: "Display",
            label: "Display",
            type: "text",
            placeholder: "e.g. 15.6-inch Full HD IPS"
        },

        {
            name: "Graphics",
            label: "Graphics",
            type: "text",
            placeholder: "e.g. Intel Iris Xe"
        },

        {
            name: "Battery Condition",
            label: "Battery Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Average",
                "Poor",
                "Battery Replaced"
            ]
        },

        {
            name: "Keyboard Condition",
            label: "Keyboard Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Wear",
                "Some Keys Worn",
                "Some Keys Not Working"
            ]
        },

        {
            name: "Body Condition",
            label: "Body Condition",
            type: "select",
            options: [
                "Excellent",
                "Good",
                "Minor Scratches",
                "Visible Scratches",
                "Dented"
            ]
        },

        {
            name: "Repair History",
            label: "Repair History",
            type: "select",
            options: [
                "No Repair",
                "Battery Replaced",
                "Display Replaced",
                "Keyboard Replaced",
                "Motherboard Repaired",
                "Other Repair"
            ]
        }

    ]

};


const form=document.getElementById('nx997-form');if(!form)return;
const $=id=>document.getElementById(id);
const category=$('Category'),brand=$('Brand'),model=$('Model'),title=$('Title'),condition=$('Condition'),price=$('ExpectedPrice'),audience=$('Audience'),description=$('Description');
const specBox=$('nx997-specs'),brandList=$('nx997-brands'),inputs=$('nx997-photo-inputs');
const specMemory=new Map();let activeCategory=category.value;
try {
  const initial=JSON.parse(specBox.dataset.initial||'[]');
  specMemory.set(activeCategory,new Map(initial.map(x=>[x.Name??x.name,x.Value??x.value??''])));
}catch{}
function storeSpecs(){
  const values=new Map();
  for(const e of specBox.querySelectorAll('[data-spec-name]'))values.set(e.dataset.specName,e.value);
  specMemory.set(activeCategory,values);
}
function renderCategory(){
  brandList.replaceChildren();
  for(const value of categoryBrands[category.value]||[]){const op=document.createElement('option');op.value=value;brandList.append(op);}
  const current=specifications[category.value]||[], remembered=specMemory.get(category.value)||new Map();
  specBox.replaceChildren();
  $('nx997-specs-hint').hidden=current.length>0;
  for(const [index,spec] of current.entries()){
    const group=document.createElement('div');group.className='nx997-field';
    const hidden=document.createElement('input');hidden.type='hidden';hidden.name='Specifications['+index+'].Name';hidden.value=spec.name;
    const label=document.createElement('label');label.htmlFor='nx997-spec-'+index;label.textContent=spec.label;
    const field=document.createElement(spec.type==='select'?'select':'input');
    field.id=label.htmlFor;field.name='Specifications['+index+'].Value';field.dataset.specName=spec.name;
    if(spec.type==='select'){
      const empty=document.createElement('option');empty.value='';empty.textContent='Not specified';field.append(empty);
      for(const value of spec.options){const option=document.createElement('option');option.value=value;option.textContent=value;field.append(option);}
      const prev=remembered.get(spec.name);
      if(prev&&!spec.options.includes(prev)){const option=document.createElement('option');option.value=prev;option.textContent=prev;field.append(option);}
    }else{
      field.type=spec.type;field.placeholder=spec.placeholder||'Optional';
      if(spec.min!==undefined)field.min=spec.min;
      if(spec.max!==undefined)field.max=spec.max;
      if(field.type==='text')field.maxLength=500;
    }
    field.value=remembered.get(spec.name)||'';group.append(label,hidden,field);specBox.append(group);
  }
}
category.addEventListener('change',()=>{storeSpecs();activeCategory=category.value;renderCategory();preview();});
renderCategory();
function preview(){
  $('nx997-preview-title').textContent=title.value.trim()||'Your device title';
  $('nx997-preview-category').textContent=category.value||'DEVICE CATEGORY';
  $('nx997-preview-detail').textContent=[brand.value.trim(),model.value.trim(),condition.value].filter(Boolean).join(' · ')||'Brand · Model · Condition';
  const amount=Number(price.value);
  $('nx997-preview-price').textContent=amount>0?amount.toLocaleString('en-US',{maximumFractionDigits:2})+' MMK':'— MMK';
  $('nx997-preview-audience').textContent=({0:'Public',1:'Friends only',2:'Private'})[audience.value]||'Visibility';
  $('nx997-char').textContent=description.value.length+' / 1200';
}
for(const e of [brand,model,title,condition,price,audience,description]){e.addEventListener('input',preview);e.addEventListener('change',preview);}
preview();
let urls=[], nextPicker=1, submitting=false;
const maxIndividual=10*1024*1024,maxTotal=48*1024*1024,maxCount=8;
function allFiles(){return Array.from(inputs.querySelectorAll('input[type=file]')).flatMap(e=>Array.from(e.files||[]));}
function photoProblem(files){
  if(files.length>maxCount)return 'Choose up to 8 photos. Remove a selection and choose fewer.';
  if(files.some(f=>!f.size||f.size>maxIndividual))return 'Each photo must be non-empty and no larger than 10 MiB.';
  if(files.reduce((sum,f)=>sum+f.size,0)>maxTotal)return 'The selected photos exceed 48 MiB combined.';
  if(files.some(f=>!['image/jpeg','image/jpg','image/png','image/webp'].includes(f.type)&&!(/\.(jpe?g|png|webp)$/i.test(f.name))))return 'Choose JPG, PNG or WebP. Convert HEIC/HEIF first.';
  return '';
}
function bindPicker(row){
  const picker=row.querySelector('input'),remove=row.querySelector('button');
  picker.addEventListener('change',photosChanged);
  remove.addEventListener('click',()=>{picker.value='';if(picker.id!=='nx997-photos')row.remove();photosChanged();});
}
function photosChanged(){
  for(const u of urls)URL.revokeObjectURL(u);urls=[];
  const grid=$('nx997-photo-grid'),cover=$('nx997-cover'),placeholder=$('nx997-cover-placeholder');grid.replaceChildren();cover.hidden=true;cover.removeAttribute('src');placeholder.hidden=false;
  const files=allFiles(),problem=photoProblem(files);
  $('nx997-photo-error').textContent=problem;$('nx997-preview-count').textContent=files.length+' photo'+(files.length===1?'':'s');
  const pickers=Array.from(inputs.querySelectorAll('.nx997-photo-picker'));
  for(const row of pickers){const empty=!row.querySelector('input').files.length;row.querySelector('button').hidden=empty&&row.querySelector('input').id==='nx997-photos';}
  $('nx997-add-photos').hidden=files.length>=maxCount||pickers.length>=maxCount;
  if(!problem)for(const [i,file] of files.entries()){
    const url=URL.createObjectURL(file);urls.push(url);
    const item=document.createElement('figure'),img=document.createElement('img'),caption=document.createElement('figcaption');
    img.src=url;img.alt='Selected photo '+(i+1);caption.textContent=i===0?'Cover · '+file.name:file.name;item.append(img,caption);grid.append(item);
    if(i===0){cover.src=url;cover.hidden=false;placeholder.hidden=true;}
  }
}
bindPicker(inputs.querySelector('.nx997-photo-picker'));
$('nx997-add-photos').addEventListener('click',()=>{
  if(inputs.children.length>=maxCount)return;
  const row=document.createElement('div');row.className='nx997-photo-picker';
  const label=document.createElement('label'),picker=document.createElement('input'),remove=document.createElement('button');
  picker.type='file';picker.name='photos';picker.id='nx997-photos-'+(++nextPicker);picker.multiple=true;picker.accept=$('nx997-photos').accept;
  label.htmlFor=picker.id;label.textContent='Additional photos';remove.type='button';remove.className='nx997-remove';remove.textContent='Remove selection';
  row.append(label,picker,remove);inputs.append(row);bindPicker(row);photosChanged();picker.focus();
});
photosChanged();
$('nx997-cover').addEventListener('error',()=>{$('nx997-cover').hidden=true;$('nx997-cover-placeholder').hidden=false;});
form.addEventListener('submit',e=>{
  if(submitting){e.preventDefault();return;}
  const problem=photoProblem(allFiles());
  if(problem){e.preventDefault();$('nx997-photo-error').textContent=problem;$('nx997-photos').focus();return;}
  submitting=true;$('nx997-save').disabled=true;$('nx997-save-label').textContent='Publishing…';
  $('nx997-submit-status').textContent='Uploading to Nexora. Keep this page open until the listing is confirmed.';
  form.setAttribute('aria-busy','true');
});
window.addEventListener('pageshow',()=>{submitting=false;$('nx997-save').disabled=false;$('nx997-save-label').textContent='Publish listing';form.removeAttribute('aria-busy');});
})();
